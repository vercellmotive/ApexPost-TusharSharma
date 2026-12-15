extern alias admin;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using AdminApi = admin::ApexPost.Admin.Api.AdminApi;
using AdminClaims = admin::ApexPost.Admin.Auth.AdminClaims;

namespace ApexPost.UnitTests.Admin;

/// <summary>
/// Plays the ApexPost API for component tests: each request is matched by method and path to a canned response, and
/// every request is recorded so a test can check what the panel sent.
/// </summary>
public sealed class StubApi : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, (HttpStatusCode Status, string? Json)> _responses = new();

    public ConcurrentQueue<(HttpMethod Method, string Path, string? Authorization, string? Body)> Requests { get; } = new();

    /// <summary>The query string of every request, in order ("?page=1&amp;pageSize=20").</summary>
    public ConcurrentQueue<string> Queries { get; } = new();

    public void Respond(HttpMethod method, string path, HttpStatusCode status, object? body = null) =>
        _responses[$"{method} {path}"] = (status, body is null ? null : JsonSerializer.Serialize(body, JsonSerializerOptions.Web));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Enqueue((request.Method, path, request.Headers.Authorization?.ToString(), body));
        Queries.Enqueue(request.RequestUri.Query);
        if (!_responses.TryGetValue($"{request.Method} {path}", out var canned))
        {
            return new HttpResponseMessage(HttpStatusCode.NotImplemented);
        }

        var response = new HttpResponseMessage(canned.Status);
        if (canned.Json is not null)
        {
            var mediaType = (int)canned.Status >= 400 ? "application/problem+json" : "application/json";
            response.Content = new StringContent(canned.Json, Encoding.UTF8, mediaType);
        }

        return response;
    }

    public static object Problem(int status, string title, string? detail = null, object? errors = null) =>
        errors is null
            ? new { type = "https://tools.ietf.org/html/rfc9110", title, status, detail, traceId = "00-test-trace-00" }
            : new { type = "https://tools.ietf.org/html/rfc9110", title, status, detail, errors, traceId = "00-test-trace-00" };

    public static object Shipment(string trackingNumber = "APX-10000001", string status = "Created", string name = "Mia Fictional") => new
    {
        trackingNumber,
        originBranchCode = "B001",
        recipient = new { name, phone = "+61 2 5550 1234", address = "12 Example Lane", city = "Sydney" },
        weightKg = 2.5,
        status,
        latestScan = (object?)null,
        createdAtUtc = "2026-11-09T01:00:00Z",
        updatedAtUtc = "2026-11-09T01:00:00Z",
    };
}

internal sealed class StubHttpClientFactory(StubApi api) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(api, disposeHandler: false) { BaseAddress = new Uri("https://localhost/") };
}

internal static class AdminTestContext
{
    public const string Token = "test-access-token";

    /// <summary>Registers what the panel's pages need, with a signed-in user whose token is valid for <paramref name="validFor"/>.</summary>
    public static StubApi UseAdminServices(this BunitContext context, string role = "Admin", TimeSpan? validFor = null)
    {
        var api = new StubApi();
        var authorization = context.AddAuthorization();
        authorization.SetAuthorized("Ada Testadmin");
        authorization.SetRoles(role);
        authorization.SetClaims(
            new Claim(AdminClaims.AccessToken, Token),
            new Claim(AdminClaims.ExpiresAt, DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromMinutes(30)).ToString("O", CultureInfo.InvariantCulture)));
        authorization.SetPolicies(role == "Admin" ? ["AdminPanel", "CanEdit"] : ["AdminPanel"]);
        context.Services.AddSingleton<IHttpClientFactory>(new StubHttpClientFactory(api));
        context.Services.AddSingleton(TimeProvider.System);
        context.Services.AddLogging();
        context.Services.AddScoped<AdminApi>();
        return api;
    }
}
