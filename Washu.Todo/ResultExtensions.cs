namespace Washu.Todo;

using Microsoft.AspNetCore.Http.HttpResults;

public static class ResultExtensions
{
    extension(TypedResults)
    {
        public static Conflict<ApiProblemDetails> ConcurrencyConflict(string entityName, string instance) =>
            TypedResults.Conflict(new ApiProblemDetails
            {
                Title = "A conflict has occured",
                Detail =
                    $"This {entityName.ToLowerInvariant()} has already been modified or deleted. Please try again or refresh",
                Status = 409,
                Instance = instance
            });
    }
}