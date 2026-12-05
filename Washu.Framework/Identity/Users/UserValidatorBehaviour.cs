namespace Washu.Framework.Identity.Users;

using Mediator;
using System.Reflection;
using Washu.Framework;
using Washu.Framework.Extensions;

public sealed class UserValidatorBehaviour<TMessage, TResponse>(
    CurrentUser currentUser,
    ISender sender
    ) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : IResultFactory<TResponse>
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (!MessageMetadataCache<TMessage>.HasRequireValidUserAttribute)
            return await next(message, cancellationToken);
        var user = await currentUser.GetUserAsync();
        var error = new UserNotFoundError();
        if (message is ICarriesUserId carriesUserId && user.UserId != carriesUserId.UserId)
            return TResponse.Error(error);
        
        if (user is { UserId: { } userId, SecurityStamp: { } securityStamp } &&
            await sender.Send(new FindUserByIdQuery(userId), cancellationToken) is { } applicationUser &&
            applicationUser.SecurityStamp == securityStamp)
            return await next(message, cancellationToken);
        return TResponse.Error(error);
    }
}
