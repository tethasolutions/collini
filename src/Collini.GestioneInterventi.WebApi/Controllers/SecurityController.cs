using Collini.GestioneInterventi.Application.Security;
using Collini.GestioneInterventi.Application.Security.DTOs;
using Collini.GestioneInterventi.Domain.Security;
using Collini.GestioneInterventi.WebApi.Auth;
using Collini.GestioneInterventi.WebApi.Models.Security;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Collini.GestioneInterventi.WebApi.Controllers;

[RequireUser]
public class SecurityController : ColliniApiController
{
    private readonly ISecurityService service;

    public SecurityController(ISecurityService service)
    {
        this.service = service;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<UserDto> Login(LoginModel model)
    {
        return await service.Login(model.UserName, model.Password);
    }

    [HttpPost("logout")]
    [AllowPasswordChange]
    public IActionResult Logout()
    {
        return Ok();
    }

    [HttpGet("users")]
    [RequireRole(Role.Administrator)]
    public async Task<DataSourceResult> GetUsers([DataSourceRequest] DataSourceRequest request)
    {
        var result = await service.Query()
            .Where(x => x.UserName != "Administrator")
            .ToDataSourceResultAsync(request);

        return result;
    }

    [HttpPost("users")]
    [RequireRole(Role.Administrator)]
    public async Task<IActionResult> CreateUser(UpdateUserRequest request)
    {
        var user = new UserDto(request.UserName, request.Enabled, request.Role, request.EmailAddress, null, request.ColorHex, request.Name, request.Surname);
        var result = await service.Register(user, request.Password);
        result.AccessToken = null;

        return CreatedAtAction(nameof(GetUser), new { result.Id }, result);
    }

    [HttpPost("users/require-password-change")]
    [RequireRole(Role.Administrator)]
    public async Task<IActionResult> RequirePasswordChangeForAll()
    {
        await service.RequirePasswordChangeForAll();

        return NoContent();
    }

    [HttpPut("users/{id}")]
    [RequireRole(Role.Administrator)]
    public async Task<IActionResult> UpdateUser(long id, UpdateUserRequest request)
    {
        await service.ExecuteOnUser(id,
            async context =>
            {
                await context.ChangeUserName(request.UserName);

                if (!string.IsNullOrEmpty(request.Password) && !context.VerifyPassword(request.Password))
                {
                    await context.ChangePassword(request.Password);
                }

                await context.EnableUser(request.Enabled);
                context.ChangeEmailAddress(request.EmailAddress);
                context.ChangeName(request.Name, request.Surname);
                context.ChangeColor(request.ColorHex);
            });

        return NoContent();
    }

    [HttpGet("users/{id}")]
    [RequireRole(Role.Administrator)]
    public async Task<UserDto> GetUser(long id)
    {
        var user = await service.GetUser(id);
        // il codice di accesso di un altro utente non esce mai
        user.AccessToken = null;

        return user;
    }

    [HttpPut("users/current")]
    public async Task<UserDto> UpdateProfile(UpdateProfileModel model)
    {
        return await service.UpdateProfile(model.Name, model.Surname, model.EmailAddress, model.ColorHex);
    }

    [HttpGet("users/current")]
    [AllowPasswordChange]
    public async Task<UserDto> GetCurrentUser()
    {
        return await service.GetCurrentUser();
    }

    [HttpPost("users/current/changepassword")]
    [AllowPasswordChange]
    public async Task<ActionResult<UserDto>> ChangeCurrentUserPassword(ChangeUserPasswordModel model)
    {
        var user = await service.ChangeCurrentUserPassword(model.CurrentPassword, model.NewPassword);

        return user;
    }
}