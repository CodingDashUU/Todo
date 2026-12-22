namespace Washu.Todo.Users;

using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record FindUserByProviderKeyCommand(string ProviderKey) : ICommand<ApplicationUser?>;

public sealed class FindUserByProviderKeyHandler(
    ApplicationDbContext dbContext
) : ICommandHandler<FindUserByProviderKeyCommand, ApplicationUser?>
{
    public async Task<ApplicationUser?> ExecuteAsync(
        FindUserByProviderKeyCommand cmd,
        CancellationToken cancellationToken = default) =>
        await dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.GoogleSubject == cmd.ProviderKey, cancellationToken);
}