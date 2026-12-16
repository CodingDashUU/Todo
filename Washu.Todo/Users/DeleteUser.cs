namespace Washu.Todo.Users;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record DeleteUserRequest(string Email);

public sealed class DeleteUserEndpoint(
    IDbContextFactory<ApplicationDbContext> factory,
    ILogger<DeleteUserEndpoint> logger
) : Endpoint<DeleteUserRequest,
    Results<NotFound<ApiProblemDetails>, BadRequest<ApiValidationProblemDetails>, SignOutHttpResult>>
{
    public override void Configure() => Post("/api/me/delete");

    public override async Task<Results<NotFound<ApiProblemDetails>, BadRequest<ApiValidationProblemDetails>,
            SignOutHttpResult>>
        ExecuteAsync(DeleteUserRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", userId);
            return this.EntityNotFound("user");
        }

        if (user.Email != req.Email) ThrowError(r => r.Email, "Incorrect email provided");
        dbContext.Users.Remove(user);
        await dbContext.SaveChangesAsync(ct);
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("User with id {UserId} deleted successfully", userId);
        return TypedResults.SignOut(authenticationSchemes: [IdentityConstants.ApplicationScheme]);
    }
}