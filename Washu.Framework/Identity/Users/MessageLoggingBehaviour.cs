namespace Washu.Framework.Identity.Users;

using Mediator;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

public class MessageLoggingBehaviour <TMessage, TResponse>(ILogger<MessageLoggingBehaviour<TMessage, TResponse>> logger) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting execution of message: {Message}", MessageMetadataCache<TMessage>.MessageName);
        var timestamp = Stopwatch.GetTimestamp();
        var result = await next(message, cancellationToken);
        logger.LogInformation("Finishing execution of message: {Message} ({ElapsedTime}ms)", 
            MessageMetadataCache<TMessage>.MessageName, 
            Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds);
        return result;
    }
}