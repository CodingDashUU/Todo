namespace Washu.Todo.Identity.Users;

using Extensions;
using FastEndpoints;
using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence;
public sealed record ChangeUsernameRequest(string NewName);
public readonly record struct UserUpdatedNotification(Guid UserId) : INotification;
public readonly record struct UserNotFoundNotification(Guid UserId) : INotification;

public class ChangeUsernameValidator : Validator<ChangeUsernameRequest>
{
    public ChangeUsernameValidator() =>
        RuleFor(x => x.NewName)
            .SetValidator(new UsernameValidator());
}

public sealed class ChangeUsernameEndpoint(
    ILogger<ChangeUsernameEndpoint> logger,
    IDbContextFactory<ApplicationDbContext> factory,
    IMediator mediator
    )
    : Endpoint<ChangeUsernameRequest, Results<NotFound<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Put("/api/me/username");

    public override async Task<Results<NotFound<ApiProblemDetails>, NoContent>> ExecuteAsync(ChangeUsernameRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", userId);
            await mediator.Publish(new UserNotFoundNotification(userId), ct);
            return this.EntityNotFound("user");
        }
        user.Username = req.NewName;
        await dbContext.SaveChangesAsync(ct);
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("User with id {UserId} changed username", userId);
        await mediator.Publish(new UserUpdatedNotification(userId), ct);
        return TypedResults.NoContent();
    }
}
