namespace Washu.Todo.TodoList;

using Identity.Persistence;
using Microsoft.EntityFrameworkCore;

using TickerQ.Utilities.Base;
using TickerQ.Utilities.Interfaces;

public class DeleteTodoListJob(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    ILogger<DeleteTodoListJob> logger) : ITickerFunction
{
    [TickerFunction(nameof(DeleteTodoListJob), maxConcurrency: 1)]
    public async Task ExecuteAsync(TickerFunctionContext context,
        CancellationToken cancellationToken = new())
    {
        await using var dbContext = await dbFactory.CreateDbContextAsync(cancellationToken);
        var rowsChanged = await dbContext.TodoLists
            .IgnoreQueryFilters()
            .Where(u => u.DeletedAt <= DateTimeOffset.UtcNow.AddDays(-30))
            .ExecuteDeleteAsync(cancellationToken);
        logger.LogInformation("Todo Lists deleted: {TodoListsDeleted}", rowsChanged);
    }
}