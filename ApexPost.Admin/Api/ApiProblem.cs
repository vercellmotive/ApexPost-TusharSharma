using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;
using ApexPost.Client;

namespace ApexPost.Admin.Api;

/// <summary>What went wrong with an API call, in terms the panel acts on.</summary>
public enum ApiProblemKind
{
    /// <summary>400: the API's ValidationProblemDetails, shown next to the fields.</summary>
    Validation,

    /// <summary>401, or a token that expired before the call: the user signs in again.</summary>
    SessionExpired,

    /// <summary>403: the role does not allow it.</summary>
    Forbidden,

    /// <summary>404.</summary>
    NotFound,

    /// <summary>409: the shipment's state does not allow the change, or someone changed it first.</summary>
    Conflict,

    /// <summary>429.</summary>
    TooManyRequests,

    /// <summary>No answer: the API is down, unreachable or too slow.</summary>
    Unavailable,

    /// <summary>5xx.</summary>
    ServerError,

    /// <summary>Any other status.</summary>
    Unexpected,
}

/// <summary>
/// An API error as the panel shows it: a plain headline for the kind of problem, the API's own title and detail
/// (ProblemDetails), the field errors of a ValidationProblemDetails, and the trace id to quote. Everything is shown as
/// text: Blazor encodes it, and nothing here is ever rendered as markup.
/// </summary>
public sealed record ApiProblem(
    ApiProblemKind Kind,
    int? Status,
    string? Title,
    string? Detail,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    string? TraceId)
{
    public string Headline => Kind switch
    {
        ApiProblemKind.Validation => "Some fields need attention.",
        ApiProblemKind.SessionExpired => "Your session has expired. Sign in again.",
        ApiProblemKind.Forbidden => "You do not have permission to do that.",
        ApiProblemKind.NotFound => "Not found.",
        ApiProblemKind.Conflict => "That change is not possible right now.",
        ApiProblemKind.TooManyRequests => "Too many requests. Wait a minute and try again.",
        ApiProblemKind.Unavailable => "The ApexPost API cannot be reached. Try again shortly.",
        ApiProblemKind.ServerError => "The API could not complete the request. Try again, and quote the trace id if it keeps happening.",
        _ => "Something went wrong.",
    };

    public static ApiProblem SessionExpired() =>
        new(ApiProblemKind.SessionExpired, (int)HttpStatusCode.Unauthorized, "Session expired", "Your access token has expired.", Empty, null);

    public static ApiProblem Unavailable(string detail) =>
        new(ApiProblemKind.Unavailable, null, "API unavailable", detail, Empty, null);

    public static ApiProblem FromStatus(int status, string? title, string? detail, IReadOnlyDictionary<string, string[]>? fieldErrors = null, string? traceId = null) =>
        new(KindOf(status), status, title, detail, fieldErrors ?? Empty, traceId);

    internal static ApiProblemKind KindOf(int status) => status switch
    {
        400 => ApiProblemKind.Validation,
        401 => ApiProblemKind.SessionExpired,
        403 => ApiProblemKind.Forbidden,
        404 => ApiProblemKind.NotFound,
        409 => ApiProblemKind.Conflict,
        429 => ApiProblemKind.TooManyRequests,
        >= 500 => ApiProblemKind.ServerError,
        _ => ApiProblemKind.Unexpected,
    };

    private static readonly IReadOnlyDictionary<string, string[]> Empty = new Dictionary<string, string[]>();
}

/// <summary>The value of a successful call, or the problem of a failed one.</summary>
public sealed record ApiResult<T>(T? Value, ApiProblem? Problem)
{
    [MemberNotNullWhen(false, nameof(Problem))]
    public bool Succeeded => Problem is null;

    public static ApiResult<T> Ok(T value) => new(value, null);

    public static ApiResult<T> Fail(ApiProblem problem) => new(default, problem);
}

/// <summary>Turns what the typed client throws into an <see cref="ApiProblem"/>.</summary>
public static class ApiErrorMapper
{
    /// <summary>
    /// True for an API answer or a failure to reach the API. A cancellation the caller asked for, and any other
    /// exception, is not an API problem and is left to propagate.
    /// </summary>
    public static bool TryMap(Exception exception, CancellationToken callerToken, [NotNullWhen(true)] out ApiProblem? problem)
    {
        ArgumentNullException.ThrowIfNull(exception);
        problem = exception switch
        {
            ApexPostApiException<ValidationProblemDetails> { Result: var result } validation => ApiProblem.FromStatus(
                validation.StatusCode, result.Title, result.Detail, FieldErrors(result.Errors), TraceId(result.AdditionalProperties)),
            ApexPostApiException<ProblemDetails> { Result: var result } error => ApiProblem.FromStatus(
                error.StatusCode, result.Title, result.Detail, traceId: TraceId(result.AdditionalProperties)),
            ApexPostApiException other => ApiProblem.FromStatus(other.StatusCode, null, null),
            HttpRequestException => ApiProblem.Unavailable("The connection to the API failed."),
            TaskCanceledException when !callerToken.IsCancellationRequested => ApiProblem.Unavailable("The API did not answer in time."),
            _ => null,
        };
        return problem is not null;
    }

    private static Dictionary<string, string[]> FieldErrors(IDictionary<string, ICollection<string>>? errors) =>
        errors?.ToDictionary(error => error.Key, error => error.Value.ToArray(), StringComparer.OrdinalIgnoreCase)
        ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

    private static string? TraceId(IDictionary<string, object>? extensions) =>
        extensions is not null && extensions.TryGetValue("traceId", out var value)
            ? value switch
            {
                JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
                string text => text,
                _ => null,
            }
            : null;
}
