namespace Washu.Todo.Identity.Authentication;

using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

public sealed record RemoteFailureNotification(RemoteFailureContext Context) : INotification;
public class RemoteFailureHandler(
    ILogger<RemoteFailureHandler> logger
    ) : INotificationHandler<RemoteFailureNotification>
{
    public ValueTask Handle(RemoteFailureNotification notification, CancellationToken cancellationToken)
    {
        var context = notification.Context;
        logger.LogWarning(context.Failure, "An error occured while signing in remotely the user with connection ID {ConnectionId}", context.HttpContext.Connection.Id);
        //context.Response.Redirect($"{ApplicationRoutes.SignIn}?messageId={id}");
        context.HandleResponse();
        return ValueTask.CompletedTask;
    }
}