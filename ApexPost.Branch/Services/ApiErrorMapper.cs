using System.Net;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Turns what the typed client throws into a <see cref="DataServiceException"/> a screen can show.</summary>
internal static class ApiErrorMapper
{
    public static DataServiceException Map(Exception exception, bool signingIn)
    {
        if (exception is not ApexPostApiException api)
        {
            return IsNetworkFailure(exception)
                ? new(ServiceErrorKind.Unreachable, "Can't reach the server. Check the connection and try again.", innerException: exception)
                : new(ServiceErrorKind.Server, "The app could not read the server's answer. Try again.", innerException: exception);
        }

        var detail = (api as ApexPostApiException<ProblemDetails>)?.Result?.Detail;
        return (HttpStatusCode)api.StatusCode switch
        {
            HttpStatusCode.BadRequest => Validation(api),
            HttpStatusCode.Unauthorized when signingIn => new(ServiceErrorKind.WrongCredentials, detail ?? "The email or password is incorrect.", innerException: api),
            HttpStatusCode.Unauthorized => new(ServiceErrorKind.SessionExpired, "Session expired. Sign in again.", innerException: api),

            // On sign-in the API explains which accounts may use this app, which helps more than a general refusal.
            HttpStatusCode.Forbidden when signingIn && detail is not null => new(ServiceErrorKind.Forbidden, detail, innerException: api),
            HttpStatusCode.Forbidden => new(ServiceErrorKind.Forbidden, "You don't have permission to do this.", innerException: api),
            HttpStatusCode.NotFound => new(ServiceErrorKind.NotFound, "Shipment not found. It may have been deleted.", innerException: api),
            HttpStatusCode.Conflict => new(ServiceErrorKind.Conflict, detail ?? "The shipment has changed, so this is no longer possible.", innerException: api),
            HttpStatusCode.TooManyRequests => new(ServiceErrorKind.TooManyRequests, "Too many attempts. Wait a minute and try again.", innerException: api),
            _ => new(ServiceErrorKind.Server, "The server had a problem. Try again in a moment.", innerException: api),
        };
    }

    private static DataServiceException Validation(ApexPostApiException api)
    {
        var errors = (api as ApexPostApiException<ValidationProblemDetails>)?.Result?.Errors;
        var fields = errors?
            .Where(error => error.Value.Count > 0)
            .ToDictionary(error => error.Key, error => string.Join(" ", error.Value), StringComparer.OrdinalIgnoreCase);
        return new(ServiceErrorKind.Validation, "The server did not accept some of the details.", fields, api);
    }

    // A refused connection, a name that does not resolve, a dropped connection, or no answer before the timeout. The
    // Android handler reports some of these with the platform's own exception types.
    private static bool IsNetworkFailure(Exception exception) =>
        exception is HttpRequestException or TaskCanceledException or WebException or IOException
#if ANDROID
            or Java.IO.IOException
#endif
        ;
}
