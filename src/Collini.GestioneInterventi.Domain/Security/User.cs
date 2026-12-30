using Collini.GestioneInterventi.Domain.Docs;

namespace Collini.GestioneInterventi.Domain.Security;

public class User : BaseEntity
{
    public string? UserName { get; set; }
    public string? PasswordHash { get; set; }
    public string? Salt { get; set; }
    public string? AccessToken { get; set; }
    public bool Enabled { get; set; }
    public Role Role { get; set; }
    public string? EmailAddress { get; set; }
    public string? ColorHex { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    /// <summary>Ultima richiesta autenticata; vuoto = sessione scaduta.</summary>
    public DateTimeOffset? LastActivityAt { get; set; }
    public bool MustChangePassword { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    
    public ICollection<Activity> Activities { get; set; }

    public User()
    {
        Activities = new List<Activity>();
    }

    public bool IsSessionExpired(TimeSpan maxIdle, DateTimeOffset now)
    {
        return LastActivityAt == null || now - LastActivityAt >= maxIdle;
    }
}