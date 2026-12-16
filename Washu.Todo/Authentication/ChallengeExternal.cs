namespace Washu.Todo.Authentication;

using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;

public sealed record ChallengeExternalRequest(bool PersistSession = false);

public sealed class ChallengeExternalEndpoint : Endpoint<ChallengeExternalRequest, ChallengeHttpResult>
{
    public override void Configure()
    {
        Get("/api/auth/google");
        AllowAnonymous();
    }

    public override Task<ChallengeHttpResult> ExecuteAsync(ChallengeExternalRequest req,
        CancellationToken ct)
    {
        var callbackUrl = QueryHelpers.AddQueryString(
            IdentityRoutes.GoogleExternalCallback,
            new Dictionary<string, string?> { ["Persist"] = req.PersistSession.ToString() });
        var properties = new AuthenticationProperties
        {
            RedirectUri = callbackUrl, Items = { ["LoginProvider"] = GoogleDefaults.AuthenticationScheme }
        };

        return Task.FromResult(TypedResults.Challenge(
            properties,
            [GoogleDefaults.AuthenticationScheme]));
    }
}