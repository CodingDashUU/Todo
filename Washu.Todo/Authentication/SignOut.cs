namespace Washu.Todo.Authentication;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record SignOutRequest(bool AllSessions = false);

public class SignOutEndpoint(IDbContextFactory<ApplicationDbContext> dbContextFactory) : Endpoint<SignOutRequest, Ok>
{
    public override void Configure() => Get("/api/auth/sign-out");

    public override async Task<Ok> ExecuteAsync(SignOutRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        if (req.AllSessions)
        {
            await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
            await dbContext.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s =>
                    {
                        s.SetProperty(u => u.SecurityStamp, Guid.CreateVersion7());
                    },
                    ct
                );
        }

        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return TypedResults.Ok();
    }
}