namespace Washu.Todo.Extensions;

using Microsoft.EntityFrameworkCore;
using Persistence;

public static class WebApplicationExtensions
{
    extension(WebApplication app)
    {
        public async Task MigrateAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.MigrateAsync();
        }
    }
}