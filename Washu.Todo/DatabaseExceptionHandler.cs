namespace Washu.Todo;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

public sealed class DatabaseExceptionHandler(
    ILogger<DatabaseExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException ex) return false;
        
        logger.LogWarning(
            ex,
            "Concurrency conflict for User {UserId} on {Method} {Route}",
            httpContext.User.UserId!.Value,
            httpContext.Request.Method,
            httpContext.Request.Path.Value
        );
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(new ApiProblemDetails
        {
            Title = "A conflict has occurred",
            Detail = "This resource has already been modified or deleted. Please try again or refresh",
            Status = 409,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;

    }
}