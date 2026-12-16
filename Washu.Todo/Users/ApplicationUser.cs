namespace Washu.Todo.Users;

public sealed class ApplicationUser(string userName, string email, string googleSubject)
{
    private ApplicationUser() : this(string.Empty, string.Empty, string.Empty) { }
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public string Username
    {
        get;
        set;
    } = userName;

    public string Email { get; private set; } = email;
    public Guid SecurityStamp { get; private init; } = Guid.CreateVersion7();
    public string GoogleSubject { get; private set; } = googleSubject;
    public uint RowVersion { get; private init; }
    public DateTimeOffset CreationDate { get; private init; } = DateTimeOffset.UtcNow;
}