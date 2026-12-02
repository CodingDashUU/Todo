namespace Washu.Framework;

// ── Discriminated unions ───────────────────────────────────────────────────────
// Result      = UnitValue  | Error    (void command)
// Result<T>   = T          | Error    (command/query with a typed return value)
// ──────────────────────────────────────────────────────────────────────────────

public union Result<T>(T, Error)
{
    /// <summary>Implicitly lifts a success value into <see cref="Result{T}"/>.</summary>
    public static implicit operator Result<T>(T value) => new(value);

    /// <summary>Implicitly lifts an <see cref="Error"/> into <see cref="Result{T}"/>.</summary>
    public static implicit operator Result<T>(Error error) => new(error);
}

public union Result(UnitValue, Error)
{
    /// <summary>The singleton success value used by void commands.</summary>
    public static readonly Result Unit = new UnitValue();

    /// <summary>Implicitly lifts a <see cref="UnitValue"/> into <see cref="Result"/>.</summary>
    public static implicit operator Result(UnitValue value) => new(value);

    /// <summary>Implicitly lifts an <see cref="Error"/> into <see cref="Result"/>.</summary>
    public static implicit operator Result(Error error) => new(error);
}

/// <summary>The unit type used as the success payload for void commands.</summary>
public readonly record struct UnitValue;

// ── Closed error hierarchy ─────────────────────────────────────────────────────
// All concrete errors are sealed records so switch expressions are exhaustive.
// ──────────────────────────────────────────────────────────────────────────────

/// <summary>Base type for all domain errors. Closed: only subtypes in this assembly are permitted.</summary>
public closed record Error(string Message);

/// <summary>Another session modified or deleted the resource before this operation completed.</summary>
public sealed record ConcurrencyError()
    : Error("Your data has been modified or deleted by another session");

/// <summary>An unrecognised internal fault occurred.</summary>
public sealed record InternalError()
    : Error("There was an unknown error while processing your request");

/// <summary>One or more FluentValidation rules failed.</summary>
public sealed record ValidationError(params List<string> Errors)
    : Error("One or more validation errors have occurred");

/// <summary>
/// The requested resource could not be found.
/// <para>Pass a human-readable <paramref name="DataName"/> (e.g. <c>nameof(list)</c>) to produce
/// a contextual message; omit it for a generic "could not be found" message.</para>
/// </summary>
public sealed record NotFoundError(string DataName = "resource")
    : Error($"The {DataName.ToLowerInvariant()} could not be found");

/// <summary>
/// The authenticated user's identity could not be resolved from the current session.
/// This typically triggers a redirect to sign-in rather than a user-visible error message.
/// </summary>
public sealed record UserIdNotFoundError()
    : Error("Your session could not be verified. Please sign in again");

public sealed record UserNotFoundError() : Error("Account could not be found");

/// <summary>
/// Creates <see cref="Result"/> and <see cref="Result{T}"/> error instances from an <see cref="Error"/>
/// without reflection by exploiting the implicit conversion operators defined on the union types.
/// Falls back to Activator only for exotic response types that are neither Result nor Result&lt;T&gt;.
/// </summary>
public static class ResultFactory
{
    /// <summary>
    /// Wraps <paramref name="error"/> in a <typeparamref name="TResponse"/> that is either
    /// <see cref="Result"/>, <see cref="Result{T}"/>, or falls through (rethrowing).
    /// </summary>
    public static TResponse Error<TResponse>(Error error)
    {
        if (IsResult<TResponse>())
            return (TResponse)(object)(Result)error;

        if (IsGenericResult<TResponse>())
        {
            // Result<T>(Error) constructor takes a single argument — one of its union cases.
            var successType = typeof(TResponse).GetGenericArguments()[0];
            var genericResultType = typeof(Result<>).MakeGenericType(successType);
            return (TResponse)Activator.CreateInstance(genericResultType, error)!;
        }

        // TResponse is not a Result type — the behaviour shouldn't be wrapping errors; rethrow.
        throw new InvalidOperationException(
            $"Cannot wrap {error.GetType().Name} in {typeof(TResponse).Name}: " +
            "response type is not Result or Result<T>.");
    }

    public static bool IsResult<T>()        => typeof(T) == typeof(Result);
    public static bool IsGenericResult<T>() => typeof(T).IsGenericType &&
                                               typeof(T).GetGenericTypeDefinition() == typeof(Result<>);
}
