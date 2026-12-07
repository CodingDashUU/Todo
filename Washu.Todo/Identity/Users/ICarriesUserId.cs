namespace Washu.Todo.Identity.Users;

public interface ICarriesUserId
{
    Guid UserId { get; }
}