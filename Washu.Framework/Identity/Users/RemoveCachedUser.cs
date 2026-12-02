namespace Washu.Framework.Identity.Users;

using Mediator;
using Microsoft.Extensions.Logging;
using Washu.Framework.Extensions;
using ZiggyCreatures.Caching.Fusion;

public class RemoveCachedUserHandler(
    IFusionCache cache,
    ILogger<RemoveCachedUserHandler> logger
    ) : INotificationHandler<UserDeletedNotification>, 
        INotificationHandler<UserUpdatedNotification>, 
        INotificationHandler<UserNotFoundNotification>, 
        INotificationHandler<UserSignedInNotification>,  
        INotificationHandler<UserSignedOutNotification>
{
    public ValueTask Handle(UserDeletedNotification notification, CancellationToken cancellationToken) =>
        RemovedCachedUserAsync(notification.UserId, cancellationToken);

    public ValueTask Handle(UserUpdatedNotification notification, CancellationToken cancellationToken) =>
        RemovedCachedUserAsync(notification.UserId, cancellationToken);

    public ValueTask Handle(UserSignedInNotification notification, CancellationToken cancellationToken) =>
        RemovedCachedUserAsync(notification.UserId, cancellationToken);

    public ValueTask Handle(UserSignedOutNotification notification, CancellationToken cancellationToken) =>
        RemovedCachedUserAsync(notification.UserId, cancellationToken);

    public ValueTask Handle(UserNotFoundNotification notification, CancellationToken cancellationToken) =>
        RemovedCachedUserAsync(notification.UserId, cancellationToken);

    private async ValueTask RemovedCachedUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await cache.RemoveAsync($"user:{userId}", token: cancellationToken);
        logger.LogInformation("Removed {UserId} from cache", userId);
    }
}

public readonly record struct UserSignedInNotification(Guid UserId) : INotification;
public readonly record struct UserSignedOutNotification(Guid UserId) : INotification;