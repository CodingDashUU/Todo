namespace Washu.Todo.Tasks;

using FluentValidation;

public class GoalDateValidator : AbstractValidator<DateTimeOffset>
{
    public GoalDateValidator() =>
        RuleFor(d => d)
            .NotEmpty().WithMessage("Goal date is required");
}