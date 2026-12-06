namespace Washu.Framework.Identity.Users;

using Extensions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence;

[RequireValidUser]
public sealed record DeleteUserCommand(Guid UserId, uint UserRowVersion, string Email)
    : ICarriesUserId, ICommand<Result>;
public readonly record struct UserDeletedNotification(Guid UserId) : INotification;

public sealed class DeleteUserHandler(
    IDbContextFactory<ApplicationDbContext> factory,
    IMediator mediator,
    ILogger<DeleteUserHandler> logger) : ICommandHandler<DeleteUserCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteUserCommand command, CancellationToken ctx = default)
    {
        await using var dbContext = await factory.CreateDbContextAsync(ctx);
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == command.UserId, ctx);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", command.UserId);
            await mediator.Publish(new UserNotFoundNotification(command.UserId), ctx);
            return new UserNotFoundError();
        }
        if (user.Email != command.Email)
            return new ValidationError("The email provided was incorrect");
        if (user.RowVersion != command.UserRowVersion)
            return new ConcurrencyError();
        user.SoftDelete();
        dbContext.UpdateRowVersion(user, command.UserRowVersion);
        await dbContext.SaveChangesAsync(ctx);
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("User with id {UserId} deleted successfully", command.UserId);
        await mediator.Publish(new UserDeletedNotification(command.UserId), ctx);
        return Result.Unit;
    }
}
