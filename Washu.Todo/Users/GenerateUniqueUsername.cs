namespace Washu.Todo.Users;

using Extensions;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Persistence;
using System.Text;

public sealed record GenerateUniqueUsernameCommand: ICommand<(string Username, string DisplayName)>;

public sealed class GenerateUniqueUsernameHandler(ApplicationDbContext dbContext)
    : ICommandHandler<GenerateUniqueUsernameCommand, (string Username, string DisplayName)>
{
    public async Task<(string Username, string DisplayName)> ExecuteAsync(GenerateUniqueUsernameCommand command, CancellationToken cancellationToken)
    {
        var adjective = EnglishWords.Adjectives.GetRandomItem();
        var noun = EnglishWords.Nouns.GetRandomItem();
        var name = $"{adjective}_{noun}";
        var username = name;
        while (await dbContext.Users.AnyAsync(u => u.Username == username, cancellationToken))
            username = $"{name}_{Random.Shared.Next(100, 9999)}";
        var capitalizedAdjective = char.ToUpperInvariant(adjective[0]) + adjective[1..];
        var capitalizedNoun = char.ToUpperInvariant(noun[0]) + noun[1..];
        var displayName = $"{capitalizedAdjective} {capitalizedNoun}";
        return (username, displayName);
    }
}