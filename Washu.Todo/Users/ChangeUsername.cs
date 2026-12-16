namespace Washu.Todo.Users;

using Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record ChangeUsernameRequest(string NewName);

public class ChangeUsernameValidator : Validator<ChangeUsernameRequest>
{
    public ChangeUsernameValidator() =>
        RuleFor(x => x.NewName)
            .SetValidator(new UsernameValidator());
}

public sealed class ChangeUsernameEndpoint(
    ILogger<ChangeUsernameEndpoint> logger,
    IDbContextFactory<ApplicationDbContext> factory
)
    : Endpoint<ChangeUsernameRequest, Results<NotFound<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Put("/api/me/username");

    public override async Task<Results<NotFound<ApiProblemDetails>, NoContent>> ExecuteAsync(ChangeUsernameRequest req,
        CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", userId);
            return this.EntityNotFound("user");
        }

        user.Username = req.NewName;
        await dbContext.SaveChangesAsync(ct);
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("User with id {UserId} changed username", userId);
        return TypedResults.NoContent();
    }
}