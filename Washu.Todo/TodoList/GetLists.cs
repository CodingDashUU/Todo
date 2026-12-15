namespace Washu.Todo.TodoList;

using FastEndpoints;
using Identity.Persistence;
using Identity.Users;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Washu.Todo.Extensions;

public sealed class GetListsResponse
{
    public int Count { get; set; }
    public List<TodoListDto> Lists { get; set; } = [];
}

public sealed class GetListsEndpoint(IDbContextFactory<ApplicationDbContext> factory) : EndpointWithoutRequest<Ok<GetListsResponse>>
{
    public override void Configure() => Get("/api/lists");

    public override async Task<Ok<GetListsResponse>> ExecuteAsync(CancellationToken ct)
    {
        var response = new GetListsResponse();
        var userId = HttpContext.User.UserId!.Value;
        await using var context = await factory.CreateDbContextAsync(ct);
        response.Lists = await context.TodoLists
            .AsNoTracking()
            .ForUser(userId)
            .OrderByDescending(e => e.LastModifiedDate.HasValue)
            .ThenByDescending(e => e.LastModifiedDate)
            .ThenByDescending(e => e.CreationDate)
            .AsQueryable()
            .Select(t => new TodoListDto(t.Id, t.Name, t.CreationDate, t.LastModifiedDate, t.RowVersion))
            .ToListAsync(ct);
        response.Count = response.Lists.Count;
        return TypedResults.Ok(response);
    }
}

public sealed record TodoListDto(
    Guid Id, 
    string Name, 
    DateTimeOffset CreationDate, 
    DateTimeOffset? LastModifiedDate,
    uint ListVersion
);