namespace Washu.Todo.TodoList;

using Extensions;
using FluentValidation;
using Identity.Persistence;
using Identity.Users;
using Mediator;
using Microsoft.EntityFrameworkCore;


[RequireValidUser]
[UniqueViolationMessage("Todo list with the given name already exists")]
public sealed record CreateListCommand(string ListName) : ICommand<Result>;
public sealed class CreateListHandler(
    IDbContextFactory<ApplicationDbContext> dbContextFactory,
    CurrentUser user
    ) : ICommandHandler<CreateListCommand, Result>
{
    public async ValueTask<Result> Handle(CreateListCommand command, CancellationToken ctx = new())
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(ctx);
        if ((await user.GetUserAsync()).UserId is not { } userId) return new UserIdNotFoundError();
        dbContext.TodoLists.Add(new TodoList(userId, command.ListName));
        await dbContext.SaveChangesAsync(ctx);
        return Result.Unit;
    }
}

public class CreateListValidator : AbstractValidator<CreateListCommand>
{
    public CreateListValidator() =>
        RuleFor(m => m.ListName)
            .SetValidator(new ListNameValidator());
}
