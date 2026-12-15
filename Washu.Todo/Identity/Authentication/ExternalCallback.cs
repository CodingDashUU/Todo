namespace Washu.Todo.Identity.Authentication;

using FastEndpoints;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Diagnostics;
using System.Security.Claims;
using Users;

public sealed record ExternalCallbackRequest(bool PersistSession = false);
public sealed class ExternalCallbackEndpoint(ISender sender) : Endpoint<ExternalCallbackRequest, Results<UnauthorizedHttpResult, BadRequest<ApiProblemDetails>, Ok<ApplicationUserInfo>>>
{
    public override void Configure()
    {
        Get("/api/auth/google/callback");
        AllowAnonymous();
    }

    public override async Task<Results<UnauthorizedHttpResult, BadRequest<ApiProblemDetails>, Ok<ApplicationUserInfo>>>
        ExecuteAsync(ExternalCallbackRequest req, CancellationToken ct)
    {
        var info = await sender.Send(new GetExternalLoginInfoQuery(), ct);
        if (info is null) return TypedResults.Unauthorized();

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (email is null)
            return TypedResults.BadRequest(new ApiProblemDetails
            {
                Detail  = "Email was not found",
                Instance = HttpContext.Request.Path,
                Status = 400,
                Title = "There was a problem while signing you in"
            });
        var existingUser = await sender.Send(new FindUserByProviderKeyQuery(info.ProviderKey), ct);
        if (existingUser is not null)
        {
            await sender.Send(new SignInCommand(existingUser, req.PersistSession, info.LoginProvider), ct);
            return TypedResults.Ok(new ApplicationUserInfo(existingUser));
        }

        var user = await sender.Send(new CreateUserCommand(email, info.ProviderKey), ct);
        await sender.Send(new SignInCommand(user, req.PersistSession), ct);
        return TypedResults.Ok(new ApplicationUserInfo(user));
    }
}