namespace ApexPost.Branch.Services;

/// <summary>The kinds of failure a screen can be told about, one per row of the error table in MAUI-DESIGN.md.</summary>
public enum ServiceErrorKind
{
    /// <summary>400: the API refused some fields.</summary>
    Validation,

    /// <summary>401 on sign-in: wrong email or password.</summary>
    WrongCredentials,

    /// <summary>401 anywhere else: the token has expired or is no longer accepted.</summary>
    SessionExpired,

    /// <summary>403: the role does not allow it.</summary>
    Forbidden,

    /// <summary>404: no such shipment.</summary>
    NotFound,

    /// <summary>409: the shipment's state, or a duplicate, does not allow it.</summary>
    Conflict,

    /// <summary>429: too many requests in a minute.</summary>
    TooManyRequests,

    /// <summary>No answer at all.</summary>
    Unreachable,

    /// <summary>500, or an answer the app cannot read.</summary>
    Server,
}

/// <summary>The only exception a data service throws. Its message is written for the person using the app.</summary>
public sealed class DataServiceException(
    ServiceErrorKind kind,
    string message,
    IReadOnlyDictionary<string, string>? fieldErrors = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    public ServiceErrorKind Kind { get; } = kind;

    /// <summary>For <see cref="ServiceErrorKind.Validation"/>: the message for each field, by the API's name for it.</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; } = fieldErrors ?? new Dictionary<string, string>();

    public bool CanRetry => Kind is ServiceErrorKind.Unreachable or ServiceErrorKind.Server;
}
