using FluentValidation;
using Mediator;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using System.Reflection;
using TickerQ.DependencyInjection;
using Washu.Todo.Blazor;
using Washu.Todo.Components;
using Washu.Todo.Extensions;
using Washu.Todo.Identity.Authentication;
using Washu.Todo.Identity.Persistence;
using Washu.Todo.Identity.Roles;
using Washu.Todo.Identity.Users;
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
    var assemblies = new List<Assembly> { Assembly.GetExecutingAssembly() };
    if (Assembly.GetEntryAssembly() is { } entryAssembly) assemblies.Add(entryAssembly);
    builder.Services.AddValidatorsFromAssemblies(assemblies, filter: r => r.ValidatorType.IsPublic);
    builder.Host.UseWfLogging();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddWfRateLimiting();
    builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>(name: "Store");
    builder.Services.AddWfDbContextFactory(builder.Configuration);
    builder.Services.AddWfRadzenBlazorServer();
    builder.Services.AddWfIdentityServices();
    builder.Services.AddFusionCaching();
    builder.Services.AddUserTimeZoneProvider();
    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddNoOpAntiforgeryProvider();
    builder.Services.AddOpenApi();
    builder.Services
        .AddDefaultAuthentication()
        .AddWfExternalCookie()
        .AddWfApplicationCookie()
        .AddWfGoogle(builder.Configuration);
    builder.Services.AddWfTickerQ(
        builder,
        [
            new CronJobRequest(nameof(DeleteUserJob), "0 0 0 * * *", SkipAfter: TimeSpan.FromHours(23)),
            new CronJobRequest(nameof(DeleteTodoListJob), "0 0 0 * * *", TimeSpan.FromHours(23))
        ]
    );
    builder.Services.AddMediator(opts =>
    {
        opts.PipelineBehaviors =
        [
            typeof(MessageLoggingBehaviour<,>), typeof(UserValidatorBehaviour<,>), typeof(MessageValidatorBehaviour<,>),
            typeof(DatabaseHandlerBehaviour<,>)
        ];
        opts.ServiceLifetime = ServiceLifetime.Scoped;
    });
    var app = builder.Build();
    await app.MigrateAsync();
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseExceptionHandler(ApplicationRoutes.Error, createScopeForErrors: true);
    app.UseStatusCodePagesWithReExecute(ApplicationRoutes.NotFound, createScopeForStatusCodePages: true);
    app.UseForwardedHeaders();
    app.UseHsts();
    app.UseHttpsRedirection();
    app.MapStaticAssets();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapWfHealthChecks();
    ExternalEndpoints.AddRoutes(app);
    SignOutEndpoints.AddRoutes(app);
    app.UseTickerQ();
    app.MapWfRazorComponents<App>();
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
