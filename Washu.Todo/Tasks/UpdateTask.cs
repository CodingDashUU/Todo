namespace Washu.Todo.Tasks;

using FluentValidation;
using Framework;
using Framework.Identity;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Persistence;
using TodoList;
using Washu.Framework.Extensions;
using Washu.Framework.Identity.Users;
using Washu.Todo.Extensions;

[RequireValidUser]
[UniqueViolationMessage("Task with the given name already exists")]
public sealed record UpdateTaskCommand(
    TaskEntry Task,
    string NewTaskName,
    DateTimeOffset NewGoalDate,
    TaskPriority NewTaskPriority,
    TodoList List) : ICommand<Result>;
public sealed class UpdateTaskHandler(
    IDbContextFactory<TodoDbContext> factory,
    CurrentUser user
    ) : ICommandHandler<UpdateTaskCommand, Result>
{
    public async ValueTask<Result> Handle(UpdateTaskCommand command, CancellationToken ctx = new())
    {
        if ((await user.GetUserAsync()).UserId is not { } userId) return new UserIdNotFoundError();
        await using var dbContext = await factory.CreateDbContextAsync(ctx);
        var list = await dbContext.TodoLists.ForUser(userId).ByTodoList(command.List.Id, ctx);
        var task = await  dbContext.Tasks.ForTodoList(command.List.Id).ByTask(command.Task.Id, ctx);
        if (list is null)
            return new NotFoundError(nameof(list));
        if (task is null) return new NotFoundError(nameof(task));
        var taskNameChanged = command.NewTaskName != task.Name;
        var goalDateChanged = command.NewGoalDate != task.GoalDate;
        var priorityChanged = command.NewTaskPriority != task.Priority;
        if (taskNameChanged) task.Name = command.NewTaskName;
        if (goalDateChanged) task.ChangeGoalDate(command.NewGoalDate);
        if (priorityChanged) task.Priority = command.NewTaskPriority;
        if (taskNameChanged || goalDateChanged || priorityChanged)
            dbContext.UpdateEntity(list, command.List.RowVersion);
        else return Result.Unit;
        await dbContext.SaveChangesAsync(ctx);
        return Result.Unit;
    }
}

public class UpdateTaskValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskValidator()
    {
        RuleFor(m => m.NewTaskName)
            .SetValidator(new TaskNameValidator())
            .Unless(m => m.Task.Name == m.NewTaskName);
        RuleFor(m => m.NewGoalDate)
            .SetValidator(new GoalDateValidator())
            .Unless(m => m.Task.GoalDate == m.NewGoalDate);
        RuleFor(m => m)
            .Must(m => m.Task.GoalDate != m.NewGoalDate || m.Task.Name != m.NewTaskName || m.Task.Priority != m.NewTaskPriority)
            .WithMessage("You have not edited anything. Please edit one of the fields above");
    }
}
