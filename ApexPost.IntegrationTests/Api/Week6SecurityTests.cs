using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Security;
using ApexPost.Testing.Api;
using ApexPost.Testing.Tracking;
using ApexPost.Tracking.Domain;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// The Week 6 security fixes to the API, one test or more per finding in SECURITY-FINDINGS.md. The tests that check a
/// protection failed against the Week 5 code; the ones that check legitimate access (the courier who recorded a scan,
/// Admin staff) passed before and after, so the fix cannot over-redact. Output: docs/week6/evidence/sec-api-tests-*.txt.
/// </summary>
public sealed class Week6SecurityTests : IDisposable
{
    private const string Shipment = "/api/v2/shipments/APX-10000001";
    private const string OtherCourier = "CR-2002";
    private readonly ApiFactory _factory = new();

    public Week6SecurityTests()
    {
        var shipment = _factory.Store.Seed(Make.Shipment("APX-10000001"));
        _factory.Store.SeedScan(TrackingScan.Record(
            Guid.NewGuid(), shipment.Id, ScanType.Delivered, Make.CourierId, "Sydney", TestTime.Start.AddMinutes(30),
            "Left with the neighbour at number 14", "Mia Fictional", TestTime.Start.AddMinutes(31)));
    }

    public void Dispose() => _factory.Dispose();

    // SEC-04: scan history, signature names and notes.

    [Fact]
    public async Task ListScans_AnotherCourier_HidesSignatureNameAndNotes()
    {
        // Arrange
        var otherCourier = _factory.CreateClient(ApiFactory.Token([ApexPostRoles.Courier], OtherCourier));

        // Act
        var scans = await otherCourier.GetFromJsonAsync<JsonElement>($"{Shipment}/scans");

        // Assert
        var scan = scans.EnumerateArray().Single();
        Assert.Equal(Make.CourierId, scan.GetProperty("courierId").GetString());
        Assert.Equal("Sydney", scan.GetProperty("location").GetString());
        Assert.Equal(JsonValueKind.Null, scan.GetProperty("recipientSignatureName").ValueKind);
        Assert.Equal(JsonValueKind.Null, scan.GetProperty("notes").ValueKind);
    }

    [Fact]
    public async Task ListScans_CourierWhoRecordedTheScan_SeesSignatureNameAndNotes()
    {
        // Arrange
        var sameCourier = _factory.CreateClient(ApiFactory.Token([ApexPostRoles.Courier], Make.CourierId));

        // Act
        var scans = await sameCourier.GetFromJsonAsync<JsonElement>($"{Shipment}/scans");

        // Assert
        var scan = scans.EnumerateArray().Single();
        Assert.Equal("Mia Fictional", scan.GetProperty("recipientSignatureName").GetString());
        Assert.Equal("Left with the neighbour at number 14", scan.GetProperty("notes").GetString());
    }

    [Fact]
    public async Task ListScans_AdminWithoutCourierId_SeesSignatureNameAndNotes()
    {
        // Arrange
        var admin = _factory.CreateClient(ApiFactory.Token([ApexPostRoles.Admin], courierId: null));

        // Act
        var scans = await admin.GetFromJsonAsync<JsonElement>($"{Shipment}/scans");

        // Assert
        Assert.Equal("Mia Fictional", scans.EnumerateArray().Single().GetProperty("recipientSignatureName").GetString());
    }

    // SEC-05: security headers on every API response, including errors.

    [Fact]
    public async Task AnyRequest_NoToken_ErrorResponseCarriesSecurityHeaders()
    {
        // Act
        var response = await _factory.CreateAnonymousClient().GetAsync(Shipment);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task GetShipment_Authorized_ResponseIsNeverCached()
    {
        // Act
        var response = await _factory.CreateClient().GetAsync(Shipment);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);
        Assert.True(response.Headers.CacheControl?.NoStore, "A shipment holds personal data, so it must be sent with Cache-Control: no-store.");
    }

    // SEC-02: Swagger UI must not keep the bearer token in localStorage.

    [Fact]
    public async Task SwaggerUi_Development_DoesNotPersistTheTokenInBrowserStorage()
    {
        // Arrange
        using var development = new ApiFactory("Development");

        // Act
        var script = await development.CreateAnonymousClient().GetStringAsync("/swagger/index.js");

        // Assert
        Assert.Contains("\"persistAuthorization\":false", script, StringComparison.Ordinal);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal(SecurityHeaders.ApiContentSecurityPolicy, response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
