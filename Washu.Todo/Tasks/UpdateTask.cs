namespace Washu.Todo.Tasks;

using FastEndpoints;
using FluentValidation;
using Identity.Persistence;
using Identity.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using TodoList;
using Washu.Todo.Extensions;
public sealed record UpdateTaskRequest(
    Guid ListId,
    Guid TaskId,
    string NewTaskName,
    DateTimeOffset NewGoalDate,
    TaskPriority NewTaskPriority,
    [property: FromHeader("If-Matches")] uint ListVersion);

public sealed class UpdateTaskEndpoint(IDbContextFactory<ApplicationDbContext> factory) : Endpoint<UpdateTaskRequest, Results<NotFound<ApiProblemDetails>, BadRequest<ApiProblemDetails>, Conflict<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Patch("/api/lists/{listId}/tasks/{taskId}");

    public override async Task<Results<NotFound<ApiProblemDetails>, BadRequest<ApiProblemDetails>, Conflict<ApiProblemDetails>, NoContent>> ExecuteAsync(UpdateTaskRequest req,
        CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var list = await dbContext.TodoLists.ForUser(userId).ByTodoList(req.ListId, ct);
        if (list is null)
            return this.EntityNotFound("todo list");
        if (list.RowVersion != req.ListVersion)
            return this.ConcurrencyConflict("todo list");
        var task = await  dbContext.Tasks.ForTodoList(req.ListId).ByTask(req.TaskId, ct);
        if (task is null) return this.EntityNotFound("task");
        var taskNameChanged = req.NewTaskName != task.Name;
        var goalDateChanged = req.NewGoalDate != task.GoalDate;
        var priorityChanged = req.NewTaskPriority != task.Priority;
        if (taskNameChanged) task.Name = req.NewTaskName;
        if (goalDateChanged) task.ChangeGoalDate(req.NewGoalDate);
        if (priorityChanged) task.Priority = req.NewTaskPriority;
        if (taskNameChanged || goalDateChanged || priorityChanged)
            dbContext.UpdateEntity(list, req.ListVersion);
        else
            return TypedResults.BadRequest(new ApiProblemDetails
            {
                Detail = "You did not change anything. Please edit one of the fields and try again.",
                Instance = HttpContext.Request.Path,
                Status = 400,
                Title = "There was a problem while updating your task"
            });
        await dbContext.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

public class UpdateTaskValidator : Validator<UpdateTaskRequest>
{
    public UpdateTaskValidator()
    {
        RuleFor(m => m.NewTaskName)
            .SetValidator(new TaskNameValidator());
        RuleFor(m => m.NewGoalDate)
            .SetValidator(new GoalDateValidator());
    }
}
