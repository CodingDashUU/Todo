namespace Washu.Todo;

using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

public static class EndpointExtensions
{
    extension<T, TResult>(Endpoint<T, TResult> endpoint) where T : notnull
    {
        public PathString Path => endpoint.HttpContext.Request.Path;
        public NotFound<ApiProblemDetails> EntityNotFound(string entityName) => TypedResults.NotFound(
            new ApiProblemDetails
            {
                Detail = $"The {entityName.ToLowerInvariant()} with this identifier could not be found",
                Title = "This record was not found",
                Instance = endpoint.HttpContext.Request.Path,
                Status = 404
            });
    }
}