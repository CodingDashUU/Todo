namespace Washu.Todo.Users;

using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record CreateUserCommand(string Email, string GoogleSubject) : ICommand<ApplicationUser>;

public sealed class CreateUserHandler(
    IDbContextFactory<ApplicationDbContext> factory
) : ICommandHandler<CreateUserCommand, ApplicationUser>
{
    public async Task<ApplicationUser> ExecuteAsync(CreateUserCommand command, CancellationToken cancellationToken)
    {
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var username = await new GenerateUniqueUsernameCommand(command.Email).ExecuteAsync(cancellationToken);
        var user = new ApplicationUser(username, command.Email, command.GoogleSubject);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }
}