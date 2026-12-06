namespace Washu.Framework.Identity.Users;

using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence;
using Washu.Framework.Extensions;

[RequireValidUser]
[UniqueViolationMessage("This username is taken")]
public sealed record ChangeUsernameCommand(Guid UserId, uint UserRowVersion, string OldName, string NewName) : ICarriesUserId, ICommand<Result>;

public sealed class ChangeUsernameHandler(
    IDbContextFactory<ApplicationDbContext> factory, 
    IMediator mediator,
    ILogger<ChangeUsernameHandler> logger) : ICommandHandler<ChangeUsernameCommand, Result>
{
    public async ValueTask<Result> Handle(ChangeUsernameCommand command, CancellationToken ct = default)
    {
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == command.UserId, ct);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", command.UserId);
            await mediator.Publish(new UserNotFoundNotification(command.UserId), ct);
            return new UserNotFoundError();
        }
        if (user.RowVersion != command.UserRowVersion)
            return new ConcurrencyError();
        dbContext.UpdateEntity(user, command.UserRowVersion);
        user.Username = command.NewName;
        await dbContext.SaveChangesAsync(ct);
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("User with id {UserId} changed username", command.UserId);
        await mediator.Publish(new UserUpdatedNotification(command.UserId), ct);
        return Result.Unit;
    }
}
public readonly record struct UserUpdatedNotification(Guid UserId) : INotification;
public readonly record struct UserNotFoundNotification(Guid UserId) : INotification;

public class ChangeUsernameValidator : AbstractValidator<ChangeUsernameCommand>
{
    public ChangeUsernameValidator()
    {
        RuleFor(x => x.NewName)
            .SetValidator(new UsernameValidator());
            RuleFor(x => x)
            .Must(x => !x.NewName.Equals(x.OldName, StringComparison.InvariantCultureIgnoreCase)).WithMessage("New username cannot be equivalent to the old one");
    }
}
