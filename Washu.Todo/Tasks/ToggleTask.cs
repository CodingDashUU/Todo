namespace Washu.Todo.Tasks;

using FastEndpoints;
using Identity.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using Washu.Todo.Extensions;

public sealed record ToggleTaskRequest(Guid TaskId, Guid ListId, [property: FromHeader("If-Matches")] uint ListVersion);
public sealed class ToggleTaskEndpoint(
    IDbContextFactory<ApplicationDbContext> factory) : Endpoint<ToggleTaskRequest, Results<NotFound<ApiProblemDetails>, Conflict<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Patch("/api/lists/{listId}/tasks/{taskId}/toggle");

    public override async Task<Results<NotFound<ApiProblemDetails>, Conflict<ApiProblemDetails> ,NoContent>> ExecuteAsync(ToggleTaskRequest req,
        CancellationToken ct)
    {
        var userId = HttpContext.User.UserId!.Value;
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var list = await dbContext.TodoLists
            .ForUser(userId)
            .ByTodoList(req.ListId, ct);
        if (list is null)
            return this.EntityNotFound("todo list");
        if (list.RowVersion != req.ListVersion)
            return this.ConcurrencyConflict("todo list");
        var task = await dbContext.Tasks
            .ForTodoList(req.ListId)
            .ByTask(req.TaskId, ct);
        if (task is null) return this.EntityNotFound("task");
        dbContext.UpdateEntity(list, req.ListVersion);
        task.Toggle();
        await dbContext.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
