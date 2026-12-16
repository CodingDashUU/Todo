namespace Washu.Todo.Authentication;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Users;

public sealed record SignInCommand(ApplicationUser User, bool IsPersistent, string? AuthenticationMethod = null)
    : ICommand;

public sealed class SignInHandler(
    IHttpContextAccessor httpContextAccessor
) : ICommandHandler<SignInCommand>
{
    public async Task ExecuteAsync(SignInCommand command, CancellationToken ctx = new())
    {
        var context = httpContextAccessor.HttpContext ??
                      throw new InvalidOperationException("An active HttpContext is required");

        var authenticationProperties = new AuthenticationProperties { IsPersistent = command.IsPersistent };
        var userPrincipal = ClaimsPrincipal.Create(command.User);

        if (command.AuthenticationMethod is not null
            && userPrincipal.Identity is ClaimsIdentity identity)
            identity.AddClaim(new Claim(ClaimTypes.AuthenticationMethod, command.AuthenticationMethod));

        await context.SignInAsync(
            IdentityConstants.ApplicationScheme,
            userPrincipal,
            authenticationProperties);
        context.User = userPrincipal;
        await context.SignOutAsync(IdentityConstants.ExternalScheme);
    }
}