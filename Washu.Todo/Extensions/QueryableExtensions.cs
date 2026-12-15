namespace Washu.Todo.Extensions;

using Identity.Users;
using Microsoft.EntityFrameworkCore;
using Washu.Todo.Tasks;
using Washu.Todo.TodoList;

public static class QueryableExtensions
{
    extension<T>(IQueryable<T> query)
    where T : IOwnedByUser
    {
        public IQueryable<T> ForUser(Guid userId) => 
            query.Where(x => x.UserId == userId);
    }
    extension(IQueryable<TodoList> query)
    {
        public Task<TodoList?> ByTodoList(Guid listId, CancellationToken ctx = default) => query.Where(l => l.Id == listId).SingleOrDefaultAsync(ctx);
    }
    extension(IQueryable<TaskEntry> query)
    {
        public IQueryable<TaskEntry> ForTodoList(Guid listId) => query.Where(l => l.TodoListId == listId);
        public Task<TaskEntry?> ByTask(Guid taskId, CancellationToken ctx = default) => query.Where(l => l.Id == taskId).SingleOrDefaultAsync(ctx);
    }
}