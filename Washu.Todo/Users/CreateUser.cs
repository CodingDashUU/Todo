namespace Washu.Todo.Users;

using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;

public sealed record CreateUserCommand(string Email, string GoogleSubject) : ICommand<ApplicationUser>;

public sealed class CreateUserHandler(
    ApplicationDbContext dbContext
) : ICommandHandler<CreateUserCommand, ApplicationUser>
{
    public async Task<ApplicationUser> ExecuteAsync(CreateUserCommand command, CancellationToken cancellationToken)
    {
        var names = await new GenerateUniqueUsernameCommand().ExecuteAsync(cancellationToken);
        var user = new ApplicationUser(names.Username, names.DisplayName, command.Email, command.GoogleSubject);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }
}