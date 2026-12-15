namespace Washu.Todo.Identity.Users;

using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence;
using Roles;

[UniqueViolationMessage("User with this identity already exists")]
public sealed record CreateUserCommand(string Email, string GoogleSubject) : ICommand<ApplicationUser>;
public sealed class CreateUserHandler(
    IDbContextFactory<ApplicationDbContext> factory,
    ISender sender
    ) : ICommandHandler<CreateUserCommand, ApplicationUser>
{
    public async ValueTask<ApplicationUser> Handle(CreateUserCommand command, CancellationToken cancellationToken)
    {
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken); 
        var username = await sender.Send(
            new GenerateUniqueUsernameCommand(command.Email), cancellationToken);
        var user = new ApplicationUser(username, command.Email, command.GoogleSubject);
        dbContext.Users.Add(user);
        
        var role = await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(r => r.Name == InitialUserRoles.User, cancellationToken: cancellationToken);
        
        if (!await dbContext.UserRoles
                .AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == role.Id, cancellationToken: cancellationToken))
        {
            var userRole = new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id
            };
            await dbContext.UserRoles.AddAsync(userRole, cancellationToken);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }
}