namespace Washu.Todo.Users;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed class DeleteUserEndpoint(
    ApplicationDbContext dbContext
) : EndpointWithoutRequest<SignOutHttpResult>
{
    public override void Configure() => Post("/api/me/delete");

    public override async Task<SignOutHttpResult>
        ExecuteAsync(CancellationToken ct)
    {
        var userId = User.UserId!.Value;
        await dbContext.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(ct);
        return TypedResults.SignOut(authenticationSchemes: [IdentityConstants.ApplicationScheme]);
    }
}