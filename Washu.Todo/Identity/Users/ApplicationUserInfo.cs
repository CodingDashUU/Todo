namespace Washu.Todo.Identity.Users;

public sealed class ApplicationUserInfo
{
    public Guid Id { get; }
    public string Username { get; }
    public string Email { get; }
    public DateTimeOffset CreationDate { get; }
    public DateTimeOffset? LastModifiedDate { get; }
    public DateTimeOffset? LastSignedInDate { get; }
    public DateTimeOffset? LastSignedOutDate { get; }

    public ApplicationUserInfo(ApplicationUser user)
    {
        Id = user.Id;
        Username = user.Username;
        Email = user.Email;
        CreationDate = user.CreationDate;
        LastModifiedDate = user.LastModifiedDate;
        LastSignedInDate = user.LastSignedInDate;
        LastSignedOutDate = user.LastSignedOutDate;
    }
}