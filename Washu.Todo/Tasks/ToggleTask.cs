namespace Washu.Todo.Tasks;

using Identity.Persistence;
using Identity.Users;
using Mediator;
using Microsoft.EntityFrameworkCore;

using Washu.Todo.Extensions;

[RequireValidUser]
public sealed record ToggleTaskCommand(Guid TaskId, Guid ListId, uint ListRowVersion) : ICommand<Result>;

public sealed class ToggleTaskHandler(
    IDbContextFactory<ApplicationDbContext> factory,
    CurrentUser user
    ) : ICommandHandler<ToggleTaskCommand, Result>
{
    public async ValueTask<Result> Handle(ToggleTaskCommand command, CancellationToken ctx = new())
    {
        if ((await user.GetUserAsync()).UserId is not { } userId) return new UserIdNotFoundError();
        await using var dbContext = await factory.CreateDbContextAsync(ctx);
        var list = await dbContext.TodoLists
            .ForUser(userId)
            .ByTodoList(command.ListId, ctx);
        var task = await dbContext.Tasks
            .ForTodoList(command.ListId)
            .ByTask(command.TaskId, ctx);
        if (list is null)
            return new NotFoundError(nameof(list));
        if (task is null) return new NotFoundError(nameof(task));
        dbContext.UpdateEntity(list, command.ListRowVersion);
        task.Toggle();
        await dbContext.SaveChangesAsync(ctx);

        return Result.Unit;
    }
}
