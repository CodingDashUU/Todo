namespace Washu.Todo.Tasks;

using Microsoft.EntityFrameworkCore;
using Todo;
using Extensions;
using FastEndpoints;
using Identity.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
public sealed record CreateTaskRequest(
    Guid ListId, 
    [property: FromHeader("If-Matches")] uint ListVersion, 
    string TaskName, 
    TaskPriority TaskPriority, 
    DateTimeOffset GoalDate);

public sealed class CreateTaskEndpoint(IDbContextFactory<ApplicationDbContext> dbContextFactory)
    : Endpoint<
        CreateTaskRequest, 
        Results<NotFound<ApiProblemDetails>, Conflict<ApiProblemDetails>, Created<TaskEntry>>
    >
{
    public override void Configure() => Post("/api/lists/{listId}/tasks");

    public override async Task<Results<NotFound<ApiProblemDetails>, Conflict<ApiProblemDetails>, Created<TaskEntry>>> ExecuteAsync(CreateTaskRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
        var list = await dbContext.TodoLists
            .ForUser(userId)
            .ByTodoList(req.ListId, ct);
        if (list is null)
            return this.EntityNotFound("todo list");
        if (list.RowVersion != req.ListVersion)
            return this.ConcurrencyConflict("todo list");
        var count = await dbContext.Tasks.ForTodoList(req.ListId).CountAsync(ct);
        if (count >= 1000)
            return TypedResults.Conflict(new ApiProblemDetails
            {
                Detail = $"List cannot contain more than 1000 items (current length: {count})",
                Title = "There was a problem while creating your task",
                Status = 409,
                Instance = HttpContext.Request.Path
            });
        dbContext.UpdateEntity(list, req.ListVersion);
        var newEntry = new TaskEntry(req.TaskName, req.GoalDate, list.Id) { Priority = req.TaskPriority };
        dbContext.Tasks.Add(newEntry);
        await dbContext.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/lists/{list.Id}/tasks/{newEntry.Id}", newEntry);
    }
}

public class CreateTaskValidator : Validator<CreateTaskRequest>
{
    public CreateTaskValidator()
    {
        RuleFor(x => x.TaskName)
            .SetValidator(new TaskNameValidator());
        RuleFor(x => x.GoalDate)
            .SetValidator(new GoalDateValidator());
    }
}
