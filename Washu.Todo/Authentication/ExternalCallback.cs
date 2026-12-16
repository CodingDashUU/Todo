namespace Washu.Todo.Authentication;

using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;
using Users;

public sealed record ExternalCallbackRequest(bool PersistSession = false);

public sealed class ExternalCallbackEndpoint : Endpoint<ExternalCallbackRequest,
    Results<UnauthorizedHttpResult, BadRequest<ApiProblemDetails>, Ok<ApplicationUserInfo>>>
{
    public override void Configure()
    {
        Get(IdentityRoutes.GoogleExternalCallback);
        AllowAnonymous();
    }

    public override async Task<Results<UnauthorizedHttpResult, BadRequest<ApiProblemDetails>, Ok<ApplicationUserInfo>>>
        ExecuteAsync(ExternalCallbackRequest req, CancellationToken ct)
    {
        var info = await new GetExternalInfoCommand().ExecuteAsync(ct);
        if (info?.Principal.FindFirstValue(ClaimTypes.Email) is not { } email)
            return TypedResults.BadRequest(new ApiProblemDetails
            {
                Detail = "Incomplete data, please try again",
                Instance = HttpContext.Request.Path,
                Status = 400,
                Title = "There was a problem while signing you in"
            });
        var existingUser = await new FindUserByProviderKeyCommand(info.ProviderKey).ExecuteAsync(ct);
        if (existingUser is not null)
        {
            await new SignInCommand(existingUser, req.PersistSession, info.LoginProvider).ExecuteAsync(ct);
            return TypedResults.Ok(new ApplicationUserInfo(existingUser));
        }

        var user = await new CreateUserCommand(email, info.ProviderKey).ExecuteAsync(ct);
        await new SignInCommand(user, req.PersistSession).ExecuteAsync(ct);
        return TypedResults.Ok(new ApplicationUserInfo(user));
    }
}