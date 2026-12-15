namespace Washu.Todo.Identity.Users;

using Extensions;
using FastEndpoints;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

public sealed class GetUserInfoEndpoint(ISender sender) : EndpointWithoutRequest<Results<UnauthorizedHttpResult, Ok<ApplicationUserInfo>>>
{
    public override void Configure() => Get("/api/me");

    public override async Task<Results<UnauthorizedHttpResult, Ok<ApplicationUserInfo>>> ExecuteAsync(CancellationToken ct)
    {
        var user = await sender.Send(new FindUserByIdQuery(HttpContext.User.UserId!.Value), ct);
        if (user is null) return TypedResults.Unauthorized();
        return TypedResults.Ok(new ApplicationUserInfo(user));
    }
}