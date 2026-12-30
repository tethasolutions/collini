using System.Linq.Expressions;
using AutoMapper;
using Collini.GestioneInterventi.Application.Security.DTOs;
using Collini.GestioneInterventi.Dal;
using Collini.GestioneInterventi.Domain.Security;
using Collini.GestioneInterventi.Framework.Configuration;
using Collini.GestioneInterventi.Framework.Exceptions;
using Collini.GestioneInterventi.Framework.Extensions;
using Collini.GestioneInterventi.Framework.Session;
using Microsoft.EntityFrameworkCore;

namespace Collini.GestioneInterventi.Application.Security;

public interface ISecurityService
{
    IQueryable<UserReadModel> Query();
    Task<UserDto> Login(string userName, string password);
    Task<UserDto> Register(UserDto user, string password);
    Task<UserDto> ChangeCurrentUserPassword(string currentPassword, string newPassword);
    Task<UserDto> UpdateProfile(string? name, string? surname, string? emailAddress, string? colorHex);
    Task RequirePasswordChangeForAll();
    Task<UserDto> GetUser(long id);
    Task<UserDto> GetCurrentUser();
    Task DeleteUser(long userId);
    Task<UserDto> ExecuteOnUser(long userId, Func<ISecurityContext, Task> action);
    Task<UserDto> GetAdmin();
}

public class SecurityService : ISecurityService
{
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly IRepository<User> userRepository;
    private readonly IColliniDbContext dbContext;
    private readonly IMapper mapper;
    private readonly IColliniSession session;
    private readonly ISecurityContextFactory securityContextFactory;
    private readonly IColliniConfiguration configuration;
        
    public SecurityService(
        IRepository<User> userRepository,
        IColliniDbContext dbContext,
        IMapper mapper,
        IColliniSession session,
        ISecurityContextFactory securityContextFactory,
        IColliniConfiguration configuration
    )
    {
        this.userRepository = userRepository;
        this.dbContext = dbContext;
        this.mapper = mapper;
        this.session = session;
        this.securityContextFactory = securityContextFactory;
        this.configuration = configuration;
    }

    public IQueryable<UserReadModel> Query()
    {
        return userRepository.Query()
            .AsNoTracking()
            .Project<UserReadModel>(mapper);
    }

    public async Task<UserDto> Login(string userName, string password)
    {
        const string errorMessage = "Nome utente o password non validi.";

        // senza tracciamento: il login scrive solo le colonne qui sotto, senza riportare valori letti prima
        var user = await userRepository.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserName == userName);

        if (user == null)
        {
            throw new ColliniException(errorMessage);
        }

        await CountLoginAttempt(user.Id);

        using (var context = securityContextFactory.CreateSecurityContext(user))
        {
            if (!context.VerifyPassword(password))
            {
                throw new ColliniException(errorMessage);
            }

            await context.StartSession(TimeSpan.FromHours(configuration.SessionIdleHours));
        }

        await userRepository.Query()
            .Where(e => e.Id == user.Id)
            .ExecuteUpdateAsync(e => e
                .SetProperty(u => u.AccessToken, user.AccessToken)
                .SetProperty(u => u.LastActivityAt, user.LastActivityAt)
                .SetProperty(u => u.FailedLoginCount, 0)
                .SetProperty(u => u.LockedUntil, (DateTimeOffset?)null));

        return user.MapTo<UserDto>(mapper);
    }

    /// <summary>
    /// Il tentativo si conta prima di controllare la password, con un solo comando sul database:
    /// così nemmeno richieste in parallelo superano il limite. Il login riuscito azzera il conto.
    /// </summary>
    private async Task CountLoginAttempt(long userId)
    {
        var now = DateTimeOffset.UtcNow;
        DateTimeOffset? lockedUntil = now + LockoutDuration;

        var counted = await userRepository.Query()
            .Where(e => e.Id == userId && (e.LockedUntil == null || e.LockedUntil <= now))
            .ExecuteUpdateAsync(e => e
                .SetProperty(u => u.LockedUntil, u => u.FailedLoginCount + 1 >= MaxFailedLogins ? lockedUntil : null)
                .SetProperty(u => u.FailedLoginCount, u => u.FailedLoginCount + 1 >= MaxFailedLogins ? 0 : u.FailedLoginCount + 1));

        if (counted == 0)
        {
            throw new ColliniException(
                $"Troppi tentativi errati. Riprova tra {LockoutDuration.TotalMinutes:0} minuti.");
        }
    }

    public async Task<UserDto> Register(UserDto userDto, string password)
    {
        var user = userDto.MapTo<User>(mapper);

        await ExecuteOnUser(user, async context =>
        {
            await context.EnsureUserNameIsUnique(user.UserName);
            await context.HashPasswordWithUniqueSalt(password);
            await context.GenerateUniqueAccessToken();
        });

        return user.MapTo<UserDto>(mapper);
    }

    public async Task<UserDto> ChangeCurrentUserPassword(string currentPassword, string newPassword)
    {
        var user = await GetUser(e => e.Id == session.CurrentUser.UserId);

        await ExecuteOnUser(user, async context =>
        {
            if (!context.VerifyPassword(currentPassword))
            {
                throw new ColliniException("La password attuale non è corretta.");
            }

            await context.ChangePassword(newPassword);
            user.MustChangePassword = false;
        });

        return user.MapTo<UserDto>(mapper);
    }

    public Task<UserDto> UpdateProfile(string? name, string? surname, string? emailAddress, string? colorHex)
    {
        return ExecuteOnUser(session.CurrentUser.UserId, context =>
        {
            context.ChangeName(name, surname);
            context.ChangeEmailAddress(emailAddress);
            context.ChangeColor(colorHex);

            return Task.CompletedTask;
        });
    }

    public async Task RequirePasswordChangeForAll()
    {
        // scollega anche tutti: serve un nuovo login, con un codice di accesso nuovo
        await userRepository.Query()
            .ExecuteUpdateAsync(e => e
                .SetProperty(u => u.MustChangePassword, true)
                .SetProperty(u => u.LastActivityAt, (DateTimeOffset?)null));
    }

    public async Task<UserDto> GetUser(long userId)
    {
        var user = await GetUser(e => e.Id == userId);

        return user.MapTo<UserDto>(mapper);
    }

    public Task<UserDto> GetCurrentUser()
    {
        return GetUser(session.CurrentUser.UserId);
    }

    public async Task DeleteUser(long userId)
    {
        var user = await GetUser(e => e.Id == userId);

        userRepository.Delete(user);

        await dbContext.SaveChanges();
    }

    public async Task<UserDto> ExecuteOnUser(long userId, Func<ISecurityContext, Task> action)
    {
        var user = await ExecuteOnUser(e => e.Id == userId, action);

        return user.MapTo<UserDto>(mapper);
    }

    public async Task<UserDto> GetAdmin()
    {
        var user = await GetUser(e => e.Role == Role.Administrator);
         
        return user.MapTo<UserDto>(mapper);
    }
        
    private async Task<User> GetUser(Expression<Func<User, bool>> expression, string? errorMessage = null)
    {
        var user = await userRepository.Query()
            .FirstOrDefaultAsync(expression);

        if (user == null)
        {
            throw new NotFoundException(errorMessage ?? "Utente non trovato.");
        }

        return user;
    }

    private async Task<User> ExecuteOnUser(Expression<Func<User, bool>> getUserExpression,
        Func<ISecurityContext, Task> action, string? errorMessage = null)
    {
        var user = await GetUser(getUserExpression, errorMessage);

        await ExecuteOnUser(user, action);

        return user;
    }

    private async Task ExecuteOnUser(User user, Func<ISecurityContext, Task> action)
    {
        using (var context = securityContextFactory.CreateSecurityContext(user))
        {
            await action(context);
        }

        await userRepository.InsertOrUpdate(user);
        await dbContext.SaveChanges();
    }
}