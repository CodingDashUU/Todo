namespace Washu.Framework.Identity.Users;

using Mediator;
using System.Reflection;

public static class MessageMetadataCache<TMessage>
where TMessage : IMessage
{
    public static readonly string MessageName = typeof(TMessage).Name;
    public static readonly bool HasRequireValidUserAttribute = 
        typeof(TMessage).GetCustomAttribute<RequireValidUserAttribute>() is not null;
    public static readonly string? UniqueViolationMessage =
        typeof(TMessage).GetCustomAttribute<UniqueViolationMessageAttribute>()?.Message;
}