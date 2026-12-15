namespace Washu.Todo.Extensions;

using AspNetCore;
using Identity.Persistence;
using Identity.Roles;
using Identity.Users;
using Mediator;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Primitives;
using Serilog;
using Serilog.Events;
using System.Globalization;
using System.Reflection;
using System.Threading.RateLimiting;
using TickerQ.Dashboard.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.EntityFrameworkCore.Customizer;
using TickerQ.EntityFrameworkCore.DependencyInjection;
using TickerQ.Utilities.Enums;
using TickerQ.Utilities.Models;
using ZiggyCreatures.Caching.Fusion;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
    public IServiceCollection AddFusionCaching()
    {
        services.AddMemoryCache();
        services.AddFusionCache().WithDefaultEntryOptions(new FusionCacheEntryOptions
        {
            Duration = TimeSpan.FromMinutes(5), 
            IsFailSafeEnabled = true,
            FailSafeMaxDuration = TimeSpan.FromHours(2),
            FailSafeThrottleDuration = TimeSpan.FromSeconds(30),
            FactorySoftTimeout = TimeSpan.FromMilliseconds(500), 
            FactoryHardTimeout = TimeSpan.FromSeconds(2), 
            JitterMaxDuration = TimeSpan.FromSeconds(2)
        });
        return services;
    }
    public IServiceCollection AddNoOpAntiforgeryProvider()
    {
        services.AddScoped<AntiforgeryStateProvider, NoOpAntiforgeryStateProvider>();
        services.RemoveAll<IAntiforgery>();
        services.AddSingleton<IAntiforgery, NullAntiforgery>();
        return services;
    }
    public IServiceCollection AddWfDbContextFactory(ConfigurationManager configuration, params HashSet<IInterceptor> interceptors)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        return services.AddDbContextFactory<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString);
            options.AddInterceptors([..interceptors]);
        });
    }

    public IServiceCollection AddWfRateLimiting() => services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, _) =>
                {
                    context.HttpContext.Response.Headers.RetryAfter
                        = context.Lease
                            .TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                            ? ((int)retryAfter.TotalSeconds)
                            .ToString(NumberFormatInfo.InvariantInfo)
                            : "60";
                    return ValueTask.CompletedTask;
                };
                options.AddPolicy(RateLimiterPolicy.StandardRateLimiter, httpContext =>
                {
                    if (httpContext.User.UserId is { } userId)
                        return RateLimitPartition.GetSlidingWindowLimiter(
                            partitionKey: $"user:{userId}",
                            factory: _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 100,
                                Window = TimeSpan.FromMinutes(1),
                                SegmentsPerWindow = 4,
                                QueueLimit = 0
                            });
                    if (httpContext.Connection.RemoteIpAddress?.ToString() is { } ipAddress)
                        return RateLimitPartition.GetSlidingWindowLimiter(
                            partitionKey: $"ip:{ipAddress}",
                            factory: _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 30,
                                Window = TimeSpan.FromMinutes(1),
                                SegmentsPerWindow = 4,
                                QueueLimit = 0
                            });
                    return RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: "anonymous",
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 4,
                            QueueLimit = 0
                        });
                });
            });

        public IServiceCollection AddWfTickerQ(WebApplicationBuilder builder, params List<CronJobRequest> cronJobNames)=>
            services.AddTickerQ(cronOpt =>
            {
                cronOpt.UseLicense(builder.Configuration.GetValue<string>("TickerQ:LicensePath"));
                    cronOpt.UseApplicationNamespace(
                        Assembly.GetEntryAssembly() is { } entryAssembly 
                            ? entryAssembly.GetName().Name
                            : Assembly.GetCallingAssembly().GetName().Name);
                cronOpt.SeedCronTickers(crons => 
                {
                    foreach (var job in cronJobNames)
                        crons.Add(cron =>                            
                            cron.WithExpression(job.Expression)
                            .WhenMissed(MissedExecutionPolicy.SkipAfter(job.SkipAfter))
                            .CatchUp(CronCatchUpMode.RunLatest)
                            .StartWith(job.JobName, config =>
                            {
                                config.Retries = 5;
                                config.RetryIntervals = [5, 30, 60, 90, 120];
                                config.TimeoutSeconds = 30;
                            }));
                });
                cronOpt.AddOperationalStore(efOpt =>
                {
                    efOpt.UseApplicationDbContext<ApplicationDbContext>(ConfigurationType.UseModelCustomizer);
                });
                cronOpt.EnableDetailedLogging();
                cronOpt.AddDashboard(dashboard =>
                {
                    dashboard.SetTitle("Job Monitor");
                    dashboard.SetBasePath("/tickerq");
                    if (!builder.Environment.IsDevelopment())
                        dashboard.WithCustomAuth(async context =>
                        {
                            var sender = context.RequestServices.GetRequiredService<ISender>();
                            return await sender.Send(
                                new HasPermissionQuery(CorePermissions.CanCheckBackgroundJobDashboard));
                        });
                    else dashboard.AllowAnonymousDashboard();
                });
            });
    }

    extension(ConfigureHostBuilder host)
    {
        public void UseWfLogging() =>
            host.UseSerilog((_, _, configuration) => configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.AspNetCore.Components.RenderTree.Renderer", LogEventLevel.Error)
                .MinimumLevel.Override("Microsoft.AspNetCore.SignalR", LogEventLevel.Warning)
                .MinimumLevel.Override("ZiggyCreatures.Caching.Fusion.FusionCache", LogEventLevel.Warning)
                .WriteTo.Console(outputTemplate: 
                    "[{Timestamp:HH:mm:ss} {Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}")
            );
    }
    
}
file sealed class NoOpAntiforgeryStateProvider : AntiforgeryStateProvider
{
    public override AntiforgeryRequestToken? GetAntiforgeryToken() => null;
}
file sealed class NullAntiforgery : IAntiforgery
{
    private static readonly AntiforgeryTokenSet DummyTokenSet = new(
        requestToken: "null_request_token",
        cookieToken: null,
        formFieldName: "__RequestVerificationToken",
        headerName: "X-CSRF-TOKEN"
    );

    public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext) => DummyTokenSet;

    public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => DummyTokenSet;

    public Task<bool> IsRequestValidAsync(HttpContext httpContext) => Task.FromResult(true);

    public Task ValidateRequestAsync(HttpContext httpContext) =>  Task.CompletedTask;

    public void SetCookieTokenAndHeader(HttpContext httpContext) {}
}

public sealed record CronJobRequest(string JobName, string Expression, TimeSpan SkipAfter);