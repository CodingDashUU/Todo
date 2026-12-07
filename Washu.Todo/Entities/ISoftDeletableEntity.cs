namespace Washu.Todo.Entities;

public interface ISoftDeletableEntity
{
    DateTimeOffset? DeletedAt { get; }
    void SoftDelete();
}