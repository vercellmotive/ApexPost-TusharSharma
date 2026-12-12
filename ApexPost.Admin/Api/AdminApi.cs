using System.Diagnostics;
using System.Net.Http.Headers;
using ApexPost.Admin.Auth;
using ApexPost.Client;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Api;

/// <summary>
/// The only way the panel talks to the ApexPost API. Each call gets a Week 4 typed client around a fresh HttpClient
/// from IHttpClientFactory, carrying the signed-in user's token. A token that has already expired is not sent: the
/// call fails with <see cref="ApiProblemKind.SessionExpired"/> straight away. Every call is a span in the trace, and
/// the HttpClient span below it carries the traceparent header to the API.
/// </summary>
public sealed class AdminApi(
    IHttpClientFactory httpClients,
    AuthenticationStateProvider authentication,
    TimeProvider clock,
    ILogger<AdminApi> logger)
{
    public const string ClientName = "ApexPostApi";

    internal static readonly ActivitySource Source = new("ApexPost.Admin", "1.0");

    public async Task<ApiResult<T>> CallAsync<T>(string operation, Func<IApexPostClient, CancellationToken, Task<T>> call, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(call);
        using var activity = Source.StartActivity($"Admin {operation}");
        var state = await authentication.GetAuthenticationStateAsync();
        if (!AdminSession.IsActive(state.User, clock.GetUtcNow()))
        {
            activity?.SetTag("apexpost.result", "session_expired");
            return ApiResult<T>.Fail(ApiProblem.SessionExpired());
        }

        var http = httpClients.CreateClient(ClientName);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AdminSession.AccessToken(state.User));
        try
        {
            var value = await call(new ApexPostClient(http), ct);
            return ApiResult<T>.Ok(value);
        }
        catch (Exception exception) when (ApiErrorMapper.TryMap(exception, ct, out var problem))
        {
            activity?.SetStatus(ActivityStatusCode.Error, problem.Kind.ToString());
            activity?.SetTag("apexpost.result", problem.Kind.ToString());
            logger.LogWarning("Admin {Operation} failed: {Kind} {Status} {Title}.", operation, problem.Kind, problem.Status, problem.Title);
            return ApiResult<T>.Fail(problem);
        }
    }

    /// <summary>For calls with no result, such as delete.</summary>
    public Task<ApiResult<bool>> CallAsync(string operation, Func<IApexPostClient, CancellationToken, Task> call, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(call);
        return CallAsync(operation, async (client, token) =>
        {
            await call(client, token);
            return true;
        }, ct);
    }
}
