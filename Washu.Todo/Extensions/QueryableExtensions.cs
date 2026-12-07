namespace Washu.Todo.Extensions;

using Entities;
using Identity.Users;
using Microsoft.EntityFrameworkCore;
using System.Linq.Dynamic.Core;
using Washu.Todo.Components;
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

    extension<T>(IQueryable<T> query)
        where T : class
    {
        public async Task<IQueryable<T>> ApplyDataGridFiltersAsync(LoadDataConfig config, Func<IQueryable<T>, ValueTask> onFilteredAndSorted)
        {
            if (!string.IsNullOrEmpty(config.Filter)) query = query.Where(config.Filter);
            if (!string.IsNullOrEmpty(config.OrderBy)) query = query.OrderBy(config.OrderBy);
            await onFilteredAndSorted(query);
            if (config.Skip is not null) query = query.Skip(config.Skip.Value);
            if (config.Top is not null) query = query.Take(config.Top.Value);
            return query;
        }
    }

    extension<T>(IQueryable<T> query) 
        where T : class, INamedEntity
    {
        public async Task<IQueryable<T>> ApplyDataGridDropDownFiltersAsync(LoadDataConfig config, Func<IQueryable<T>, ValueTask> onFilteredAndSorted)
        {
            if (!string.IsNullOrEmpty(config.Filter)) query = query.Where(t => t.Name.ToLower().Contains(config.Filter.ToLower()));
            if (!string.IsNullOrEmpty(config.OrderBy)) query = query.OrderBy(config.OrderBy);
            await onFilteredAndSorted(query);
            if (config.Skip is not null) query = query.Skip(config.Skip.Value);
            if (config.Top is not null) query = query.Take(config.Top.Value);
            return query;
        }
    }
}