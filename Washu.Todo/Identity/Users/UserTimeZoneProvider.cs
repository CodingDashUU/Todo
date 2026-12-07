namespace Washu.Todo.Identity.Users;

public sealed class UserTimeZoneProvider
{
    public string TimeZoneId { get; init; } = "UTC";
    public TimeZoneInfo TimeZoneInfo => field ??= TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
}