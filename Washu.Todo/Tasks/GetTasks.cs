namespace Washu.Todo.Tasks;

using FastEndpoints;
using Identity.Persistence;
using Identity.Users;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Washu.Todo.Extensions;

public record GetTasksRequest(Guid ListId);
public sealed class GetTasksEndpoint(
    IDbContextFactory<ApplicationDbContext> factory) : Endpoint<GetTasksRequest, Results<NotFound<ApiProblemDetails>, Ok<GetTasksData>>>
{
    public override void Configure() => Get("/api/lists/{listId}/tasks");

    public override async Task<Results<NotFound<ApiProblemDetails>, Ok<GetTasksData>>> ExecuteAsync(GetTasksRequest req, CancellationToken ct)
    {
        var response = new GetTasksData();
        var userId = HttpContext.User.UserId!.Value;
        await using var context = await factory.CreateDbContextAsync(ct);
        if (!await context.TodoLists.ForUser(userId).AnyAsync(list => list.Id == req.ListId, ct))
            return this.EntityNotFound("todo list");
        response.Tasks = await context.Tasks
            .AsNoTracking()
            .ForTodoList(req.ListId)
            .OrderByDescending(t => t.Priority)
            .ThenByDescending(e => e.DateCreated)
            .AsQueryable()
            .ToListAsync(ct);
        response.Count = response.Tasks.Count;
        response.CompletedTasks = response.Tasks.Count(t => t.IsCompleted);
        return TypedResults.Ok(response);
    }
}
public sealed class GetTasksData
{
    public int Count { get; set; }
    public int CompletedTasks { get; set; }
    public List<TaskEntry> Tasks { get; set; } = [];
}
