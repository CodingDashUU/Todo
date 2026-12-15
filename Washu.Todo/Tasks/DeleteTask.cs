namespace Washu.Todo.Tasks;

using FastEndpoints;
using Identity.Persistence;
using Identity.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Washu.Todo.Extensions;

public sealed record DeleteTaskRequest(
    Guid TaskId, 
    Guid ListId, 
    [property: FromHeader("If-Matches")] uint ListVersion);
public sealed class DeleteTaskEndpoint(
    IDbContextFactory<ApplicationDbContext> factory
    ) : Endpoint<DeleteTaskRequest, Results<NotFound<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Delete("/api/lists/{listId}/tasks/{taskId}");

    public override async Task<Results<NotFound<ApiProblemDetails>, NoContent>> ExecuteAsync(DeleteTaskRequest req,
        CancellationToken ct)
    {
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        var userId = HttpContext.User.UserId!.Value;
        var list = await dbContext.TodoLists
            .ForUser(userId)
            .ByTodoList(req.ListId, ct);
        if (list is null)
            return this.EntityNotFound("todo list");
        var task = await dbContext.Tasks
            .ForTodoList(req.ListId)
            .ByTask(req.TaskId, ct);
        if (task is null) return this.EntityNotFound("task");
        dbContext.UpdateEntity(list, req.ListVersion);
        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

