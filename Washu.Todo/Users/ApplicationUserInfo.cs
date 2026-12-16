namespace Washu.Todo.Users;

public sealed class ApplicationUserInfo(ApplicationUser user)
{
    public Guid Id { get; } = user.Id;
    public string Username { get; } = user.Username;
    public string Email { get; } = user.Email;
    public DateTimeOffset CreationDate { get; } = user.CreationDate;
}