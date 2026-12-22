namespace Washu.Todo.Users;

using ConsoleApp1;
using Constants;
using Extensions;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Persistence;

public sealed record ChangeDisplayNameRequest(string NewName);

public sealed class ChangeDisplayNameEndpoint(
    ApplicationDbContext dbContext
)
    : Endpoint<ChangeDisplayNameRequest, Results<UnauthorizedHttpResult, Conflict<ApiProblemDetails>, NoContent>>
{
    public override void Configure() => Put("/api/me/display-name");

    public override async Task<Results<UnauthorizedHttpResult, Conflict<ApiProblemDetails>, NoContent>> ExecuteAsync(ChangeDisplayNameRequest req,
        CancellationToken ct)
    {
        var userId = User.UserId!.Value;
        var user = await dbContext.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return TypedResults.Unauthorized();
        user.DisplayName = req.NewName;
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is
                                           {
                                               InnerException: PostgresException
                                               {
                                                   SqlState: PostgresErrorCodes.UniqueViolation
                                               }
                                           })
        {
            return TypedResults.Conflict(new ApiProblemDetails
            {
                Detail = "The username provided is taken",
                Instance = this.Path,
                Title = "A conflict has occurred",
                Status = 409
            });
        }
        return TypedResults.NoContent();
    }
}

public sealed class ChangeDisplayNameValidator : Validator<ChangeDisplayNameRequest>
{
    private static readonly HashSet<char> ValidChars = [.. CharacterSet.Letters, ' '];

    public ChangeDisplayNameValidator() =>
        RuleFor(u => u.NewName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Display name is required")
            .Length(3, 50).WithMessage(
                "Display name must be between 3 and 50 characters")
            .Must(OnlyContainsOneConsecutiveWhitespacePairs).WithMessage("Display name cannot contain more than one consecutive spaces")
            .Must(HasValidFirstCharacter).WithMessage("Display name may only begin with lower-, or uppercase characters")
            .Must(HasValidCharacters).WithMessage("Display name may only contain lower-, or uppercase characters");
    
    private static bool OnlyContainsOneConsecutiveWhitespacePairs(string input)
    {
        foreach(var i in input.Length)
            if (char.ToLowerInvariant(input[i-1]) == ' ' &&
                char.ToLowerInvariant(input[i]) == ' ')
                return false;
        return true;
    }
    private static bool HasValidFirstCharacter(string name) => CharacterSet.Letters.Contains(name[0]);
    private static bool HasValidCharacters(string name) => name.All(ValidChars.Contains);
}