namespace Washu.Todo.Extensions;

using AspNetCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Persistence;
using Serilog;
using Serilog.Events;
using System.Globalization;
using System.Threading.RateLimiting;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddWfDbContextFactory(ConfigurationManager configuration,
            params HashSet<IInterceptor> interceptors)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            return services.AddDbContextFactory<ApplicationDbContext>(options =>
            {
                options.UseNpgsql(
                    connectionString);
                options.AddInterceptors([.. interceptors]);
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
                        $"user:{userId}",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 100,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 4,
                            QueueLimit = 0
                        });
                if (httpContext.Connection.RemoteIpAddress?.ToString() is { } ipAddress)
                    return RateLimitPartition.GetSlidingWindowLimiter(
                        $"ip:{ipAddress}",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 30,
                            Window = TimeSpan.FromMinutes(1),
                            SegmentsPerWindow = 4,
                            QueueLimit = 0
                        });
                return RateLimitPartition.GetSlidingWindowLimiter(
                    "anonymous",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 10, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 4, QueueLimit = 0
                    });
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