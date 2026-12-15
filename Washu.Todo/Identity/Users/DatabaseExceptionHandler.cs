namespace Washu.Todo.Identity.Users;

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
        switch (exception)
        {
            case DbUpdateException
            {
                InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pgEx
            }:
                logger.LogWarning(
                    pgEx,
                    "Unique constraint violation on {Route} ({Constraint})",
                    $"{httpContext.Request.Method} {httpContext.Request.Path.Value}",
                    pgEx.ConstraintName);
                httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
                await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Detail = "This value is already being used. Try another one"
                }, cancellationToken: cancellationToken);
                return true;
            case DbUpdateConcurrencyException ex:
                logger.LogWarning(
                    ex,
                    "Concurrency conflict for User {UserId} on {Route}",
                    httpContext.User.UserId!,
                    $"{httpContext.Request.Method} {httpContext.Request.Path.Value}"
                );
                httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
                await httpContext.Response.WriteAsJsonAsync(TypedResults.ConcurrencyConflict(
                    "record"
                    ,httpContext.Request.Path).Value!, cancellationToken: cancellationToken);
                return true;
        }

        return false;
    }
}