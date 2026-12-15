using FastEndpoints;
using FastEndpoints.Swagger;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using NSwag;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using System.Reflection;
using TickerQ.DependencyInjection;
using Washu.Todo;
using Washu.Todo.AspNetCore;
using Washu.Todo.Extensions;
using Washu.Todo.Identity.Authentication;
using Washu.Todo.Identity.Persistence;
using Washu.Todo.Identity.Roles;
using Washu.Todo.Identity.Users;
using Washu.Todo.Tasks;
using Washu.Todo.TodoList;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Application is starting...");
    var builder = WebApplication.CreateBuilder(args);
    ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;
    builder.Host.UseWfLogging();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddWfRateLimiting();
    builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>(name: "Store");
    builder.Services.AddWfDbContextFactory(builder.Configuration);
    builder.Services.AddFusionCaching();
    builder.Services.AddNoOpAntiforgeryProvider();
    builder.Services
        .AddDefaultAuthentication()
        .AddWfExternalCookie()
        .AddWfApplicationCookie()
        .AddWfGoogle(builder.Configuration);
    builder.Services.AddAuthorization();
    builder.Services
        .AddFastEndpoints()
        .SwaggerDocument(o =>
        {
            o.EnableJWTBearerAuth = false;
            o.DocumentSettings = s =>
            {
                s.PostProcess = doc =>
                {
                    foreach (var operation in doc.Paths.Values.SelectMany(p => p.Values))
                        if (operation.Responses.TryGetValue("409", out var res) && string.IsNullOrEmpty(res.Description))
                            res.Description = "Conflict";
                };
            };
        });
    builder.Services.AddWfTickerQ(
        builder, new CronJobRequest(nameof(DeleteUserJob), "0 0 0 * * *", SkipAfter: TimeSpan.FromHours(23)), new CronJobRequest(nameof(DeleteTodoListJob), "0 0 0 * * *", TimeSpan.FromHours(23)));
    builder.Services.AddMediator(opts =>
    {
        opts.PipelineBehaviors =
        [
            typeof(MessageLoggingBehaviour<,>)
        ];
        opts.ServiceLifetime = ServiceLifetime.Scoped;
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    var app = builder.Build();
    await app.MigrateAsync();
    
    app.UseExceptionHandler();
    app.UseForwardedHeaders();
    app.UseHsts();
    app.UseHttpsRedirection();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseFastEndpoints(c =>
    {
        c.Errors.ProducesMetadataType = typeof(ApiValidationProblemDetails);
        c.Errors.ResponseBuilder = (failures, ctx, statusCode) =>
        {
            return new ApiValidationProblemDetails
            {
                Title = "One or more failures have occured",
                Instance = ctx.Request.Path,
                Status = statusCode,
                Errors = failures
                    .GroupBy(f => f.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(f => f.ErrorMessage).ToArray()
                    )
            };
        };
        c.Endpoints.Configurator = ep =>
        {
            ep.Options(x => x.RequireRateLimiting(RateLimiterPolicy.StandardRateLimiter));
            ep.Description(b => b
                .Produces<ApiProblemDetails>(429)
                .Produces<ApiProblemDetails>(500));
        };
    });
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerGen();
        app.MapScalarApiReference(options =>
        {
            options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
        });
    }
    app.MapWfHealthChecks();
    SignOutEndpoints.AddRoutes(app);
    app.UseTickerQ();
    await using var serviceScope = app.Services.CreateAsyncScope();
    var sender = serviceScope.ServiceProvider.GetRequiredService<ISender>();
    await sender.Send(new AddRolesCommand(InitialUserRoles.Roles));
    await sender.Send(new AddPermissionsCommand([
        new PermissionRequest(CorePermissions.CanCheckBackgroundJobDashboard, InitialUserRoles.Admin)
    ]));
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly due to an exception during startup");
}
finally
{
    await Log.CloseAndFlushAsync();
}
