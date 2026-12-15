namespace Washu.Todo;

public class ApiValidationProblemDetails
{
    public required string Title { get; init; }
    public required int Status { get; init; }
    public required string Instance { get; init; }
    public required Dictionary<string, string[]> Errors { get; init; }
}