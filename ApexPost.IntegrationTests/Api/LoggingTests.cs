extern alias api;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Security;
using ApexPost.Testing.Api;
using ApexPost.Testing.Observability;
using ApexPost.Testing.Tracking;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// A5: the real API pipeline, with a sink that keeps every log event. It proves what the API logs for a request and
/// that passwords, emails, tokens and recipient details never reach any sink.
/// </summary>
public sealed class LoggingTests : IDisposable
{
    private readonly CapturingSink _sink = new();
    private readonly ApiFactory _factory = new();
    private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<api::Program> _logged;

    public LoggingTests()
    {
        _factory.Store.Seed(Make.Shipment("APX-10000001"));
        _logged = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<ILogEventSink>(_sink)));
    }

    public void Dispose()
    {
        _logged.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task SignInAndUpload_WithSecretsAndPersonalData_NoneReachesTheLogs()
    {
        // Arrange
        var anonymous = _logged.CreateClient();
        var token = ApiFactory.Token([ApexPostRoles.Courier], Make.CourierId);
        var courier = _logged.CreateClient();
        courier.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var scan = new { scanId = Make.NewScanId(), scanType = "Delivered", courierId = Make.CourierId, location = "Sydney", scannedAtUtc = TestTime.Start.AddMinutes(30), notes = "Gate code 4417", recipientSignatureName = "Zelda Fictionalperson" };

        // Act
        await anonymous.PostAsJsonAsync("/api/v2/auth/token", new { email = FakeStaff.AdminEmail, password = FakeStaff.Password });
        await anonymous.PostAsJsonAsync("/api/v2/auth/token", new { email = FakeStaff.AdminEmail, password = "Wrong-Password-123" });
        await courier.PostAsJsonAsync("/api/v2/shipments/APX-10000001/scans", new { scans = new[] { scan } });

        // Assert
        var json = _sink.AllAsJson();
        Assert.NotEmpty(_sink.Events);
        Assert.DoesNotContain(FakeStaff.Password, json, StringComparison.Ordinal);
        Assert.DoesNotContain("Wrong-Password-123", json, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeStaff.AdminEmail, json, StringComparison.Ordinal);
        Assert.DoesNotContain(token, json, StringComparison.Ordinal);
        Assert.DoesNotContain("Zelda", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Gate code", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnyRequest_SignedIn_RequestEventHasUserRoleCorrelationAndTrace()
    {
        // Arrange
        var admin = _logged.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ApiFactory.Token([ApexPostRoles.Admin], courierId: null));
        admin.DefaultRequestHeaders.Add("X-Correlation-Id", "week6-logging-test");

        // Act
        var response = await admin.GetAsync("/api/v2/shipments/APX-10000001");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("week6-logging-test", response.Headers.GetValues("X-Correlation-Id").Single());
        var request = _sink.Events.Single(logEvent => logEvent.MessageTemplate.Text.StartsWith("HTTP ", StringComparison.Ordinal));
        Assert.Equal(LogEventLevel.Information, request.Level);
        Assert.Equal("\"admin\"", request.Properties["UserId"].ToString());
        Assert.Equal("\"Admin\"", request.Properties["UserRole"].ToString());
        Assert.Equal("\"week6-logging-test\"", request.Properties["CorrelationId"].ToString());
        Assert.Equal("\"ApexPost.Api\"", request.Properties["Application"].ToString());
        Assert.Equal(200, JsonSerializer.Deserialize<int>(request.Properties["StatusCode"].ToString()));
        Assert.NotNull(request.TraceId);
    }

    [Fact]
    public async Task AnyRequest_UnsafeCorrelationHeader_IsReplacedByTheTraceId()
    {
        // Arrange
        var client = _logged.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Correlation-Id", "<script>alert(1)</script>");

        // Act
        var response = await client.GetAsync("/api/v2/shipments/APX-10000001");

        // Assert
        var correlationId = response.Headers.GetValues("X-Correlation-Id").Single();
        Assert.Matches("^[0-9a-f]{32}$", correlationId);
        Assert.DoesNotContain("<script>", _sink.AllAsJson(), StringComparison.Ordinal);
    }
}
