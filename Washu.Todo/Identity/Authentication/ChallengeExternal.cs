namespace Washu.Todo.Identity.Authentication;

using Extensions;
using FastEndpoints;
using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Persistence;
using Users;

public sealed record ChallengeExternalRequest(bool PersistSession = false);
public sealed class ChallengeExternalEndpoint(IDbContextFactory<ApplicationDbContext> factory) : Endpoint<ChallengeExternalRequest, Results<NoContent, ChallengeHttpResult>>
{
    public override void Configure()
    {
        Get("/api/auth/google");
        AllowAnonymous();
    }

    public override async Task<Results<NoContent, ChallengeHttpResult>> ExecuteAsync(ChallengeExternalRequest req,
        CancellationToken ct)
    {
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        if (HttpContext.User is { Identity.IsAuthenticated: true, UserId: { } userGuid }
            && await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userGuid, ct) is { })
            return TypedResults.NoContent();
        var callbackUrl = QueryHelpers.AddQueryString(
            IdentityRoutes.GoogleExternalCallback,
            new Dictionary<string, string?>
            {
                ["Persist"] = req.PersistSession.ToString()
            });
        var properties = new AuthenticationProperties { RedirectUri = callbackUrl, Items =
        {
            ["LoginProvider"] = GoogleDefaults.AuthenticationScheme
        } };

        return TypedResults.Challenge(
            properties,
            [GoogleDefaults.AuthenticationScheme]);
    }
}
