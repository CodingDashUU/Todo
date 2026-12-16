namespace Washu.Todo.Users;

using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record FindUserByIdCommand(Guid UserId) : ICommand<ApplicationUser?>;

public sealed class FindUserByIdHandler(
    IDbContextFactory<ApplicationDbContext> factory
) : ICommandHandler<FindUserByIdCommand, ApplicationUser?>
{
    public async Task<ApplicationUser?> ExecuteAsync(
        FindUserByIdCommand command,
        CancellationToken ct = default)
    {
        await using var dbContext = await factory.CreateDbContextAsync(ct);
        return await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == command.UserId, ct);
    }
}