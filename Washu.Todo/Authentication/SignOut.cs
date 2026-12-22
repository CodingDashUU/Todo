namespace Washu.Todo.Authentication;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record SignOutRequest(bool AllSessions = false);

public class SignOutEndpoint(ApplicationDbContext dbContext) : Endpoint<SignOutRequest, SignOutHttpResult>
{
    public override void Configure() => Get("/api/auth/sign-out");

    public override async Task<SignOutHttpResult> ExecuteAsync(SignOutRequest req, CancellationToken ct)
    {
        var userId = User.UserId!.Value;
        if (req.AllSessions)
            await dbContext.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s =>
                    {
                        s.SetProperty(u => u.SecurityStamp, Guid.CreateVersion7());
                    },
                    ct
                );
        return TypedResults.SignOut(authenticationSchemes: [IdentityConstants.ApplicationScheme]);
    }
}