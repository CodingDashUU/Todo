namespace Washu.Todo.Identity.Authentication;

using AspNetCore;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

public static class SignOutEndpoints
{
    public static void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(IdentityRoutes.SignOut, async (HttpContext context, ISender sender,
                [FromQuery] bool auditUser = true) =>
            {
                await sender.Send(new SignOutCommand(context, auditUser));
                return Results.Text("Signed out");
            })
            .RequireRateLimiting(RateLimiterPolicy.StandardRateLimiter);
        app.MapGet(IdentityRoutes.SignOutFromAllSessions, async (HttpContext context,  ISender sender) =>
            {
                await sender.Send(new SignOutFromAllSessionsCommand(context));
                return Results.Text("Signed out of all sessions");
            })
            .RequireRateLimiting(RateLimiterPolicy.StandardRateLimiter);
    }
}