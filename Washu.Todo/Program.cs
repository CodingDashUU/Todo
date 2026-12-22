using FastEndpoints;
using FastEndpoints.Swagger;
using FluentValidation;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Washu.Todo;
using Washu.Todo.AspNetCore;
using Washu.Todo.Extensions;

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
    builder.Services.AddWfDbContext(builder.Configuration);
    builder.Services
        .AddDefaultAuthentication()
        .AddWfExternalCookie()
        .AddWfApplicationCookie()
        .AddWfGoogle(builder.Configuration);
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins("http://localhost:3000")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });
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
                        if (operation.Responses.TryGetValue("409", out var res) &&
                            string.IsNullOrEmpty(res.Description))
                            res.Description = "Conflict";
                };
            };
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
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerGen();
        app.MapScalarApiReference(options =>
        {
            options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
        });
    }
    app.UseRateLimiter();
    app.UseSerilogRequestLogging();
    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseFastEndpoints(c =>
    {
        c.Errors.ProducesMetadataType = typeof(ApiValidationProblemDetails);
        c.Errors.ResponseBuilder = (failures, ctx, statusCode) =>
        {
            return new ApiValidationProblemDetails
            {
                Title = "One or more failures have occurred",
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