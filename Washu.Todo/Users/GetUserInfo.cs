namespace Washu.Todo.Users;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

public sealed class
    GetUserInfoEndpoint : EndpointWithoutRequest<Results<UnauthorizedHttpResult, Ok<ApplicationUserInfo>>>
{
    public override void Configure() => Get("/api/me");

    public override async Task<Results<UnauthorizedHttpResult, Ok<ApplicationUserInfo>>> ExecuteAsync(
        CancellationToken ct)
    {
        var user = await new FindUserByIdCommand(HttpContext.User.UserId!.Value).ExecuteAsync(ct);
        if (user is null) return TypedResults.Unauthorized();
        return TypedResults.Ok(new ApplicationUserInfo(user));
    }
}