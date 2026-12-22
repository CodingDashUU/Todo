namespace Washu.Todo.Users;

using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record FindUserByIdCommand(Guid UserId) : ICommand<ApplicationUser?>;

public sealed class FindUserByIdHandler(
    ApplicationDbContext dbContext
) : ICommandHandler<FindUserByIdCommand, ApplicationUser?>
{
    public async Task<ApplicationUser?> ExecuteAsync(
        FindUserByIdCommand command,
        CancellationToken ct = default) =>
        await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == command.UserId, ct);
}