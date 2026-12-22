namespace Washu.Todo.Extensions;

using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence;
using Users;

public static class AuthenticationBuilderExtensions
{
    extension(IServiceCollection services)
    {
        public AuthenticationBuilder AddDefaultAuthentication() => services.AddAuthentication(options =>
        {
            options.DefaultScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
        });
    }

    extension(AuthenticationBuilder builder)
    {
        public AuthenticationBuilder AddWfExternalCookie() => builder.AddCookie(IdentityConstants.ExternalScheme,
            options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.Cookie.Name = ".Washu.External";
            });

        public AuthenticationBuilder AddWfApplicationCookie() => builder.AddCookie(IdentityConstants.ApplicationScheme,
            options =>

            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.None;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
                options.Cookie.Name = ".Washu.Application";
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = async context =>
                {
                    var principal = context.Principal;
                    if (principal is not { UserId: { } userId, SecurityStamp: { } securityStamp })
                    {
                        context.RejectPrincipal();
                        return;
                    }

                    var user = await new FindUserByIdCommand(userId).ExecuteAsync();
                    if (user?.SecurityStamp != securityStamp) context.RejectPrincipal();
                };
            });

        public AuthenticationBuilder AddWfGoogle(ConfigurationManager configuration) => builder.AddGoogle(options =>
        {
            options.ClientId = configuration.GetValue<string>("ExternalProviders:Google:ClientId") ??
                               throw new InvalidOperationException("Google client id not found in configuration");
            options.ClientSecret = configuration.GetValue<string>("ExternalProviders:Google:ClientSecret") ??
                                   throw new InvalidOperationException(
                                       "Google client secret not found in configuration");
            options.CorrelationCookie.SameSite = SameSiteMode.Lax;
            options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
            options.CorrelationCookie.MaxAge = TimeSpan.FromMinutes(30);
            options.SignInScheme = IdentityConstants.ExternalScheme;
            options.Events.OnRemoteFailure = async context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILogger>();
                logger.LogWarning(context.Failure,
                    "An error occurred while signing in remotely the user with connection ID {ConnectionId}",
                    context.HttpContext.Connection.Id);
                context.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ApiProblemDetails
                    {
                        Title = "There was a problem while signing you in remotely",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = "An error occurred while signing you in remotely, please try again",
                        Instance = context.HttpContext.Request.Path
                    }, context.HttpContext.RequestAborted);
                context.HandleResponse();
            };
        });
    }
}