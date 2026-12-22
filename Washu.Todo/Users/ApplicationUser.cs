namespace Washu.Todo.Users;

public sealed class ApplicationUser(string userName, string displayName, string email, string googleSubject)
{
    private ApplicationUser() : this(string.Empty, string.Empty, string.Empty, string.Empty) { }
    public Guid Id { get; private init; } = Guid.CreateVersion7();
    public string DisplayName { get; set; } = displayName;
    public string Username { get; private init; } = userName;
    public string Email { get; private init; } = email;
    public Guid SecurityStamp { get; private init; } = Guid.CreateVersion7();
    public string GoogleSubject { get; private init; } = googleSubject;
    public uint RowVersion { get; private init; }
    public DateTimeOffset CreationDate { get; private init; } = DateTimeOffset.UtcNow;
}

public sealed class ApplicationUserInfo(ApplicationUser user)
{
    public Guid Id { get; } = user.Id;
    public string DisplayName { get; } = user.DisplayName;
    public string Username { get; } = user.Username;
    public string Email { get; } = user.Email;
    public DateTimeOffset CreationDate { get; } = user.CreationDate;
}