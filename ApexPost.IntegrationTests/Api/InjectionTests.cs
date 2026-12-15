using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Security;
using ApexPost.Testing.Api;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// Week 6, A2 and A3 (SECURITY-FINDINGS.md, SQL injection): the city filter is the API's only free-text value that
/// reaches a query. These tests run the real EF Core store on SQLite. On this branch they pass, because EF Core sends
/// the city as a parameter. On the week6-vuln-demo branch, where the city was pasted into raw SQL, the first one
/// failed: the payload returned every shipment.
/// </summary>
public sealed class InjectionTests : IDisposable
{
    private const string Shipments = "/api/v2/shipments";
    private readonly SqliteApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    private async Task<HttpClient> AdminWithTwoShipmentsAsync()
    {
        var admin = _api.CreateClient(ApexPostRoles.Admin);
        foreach (var (trackingNumber, city) in new[] { ("APX-40000001", "Sydney"), ("APX-40000002", "Perth") })
        {
            var created = await admin.PostAsJsonAsync(Shipments, new
            {
                trackingNumber,
                originBranchCode = "B001",
                recipientName = "Mia Fictional",
                recipientPhone = "+61 2 5550 1234",
                recipientAddress = "12 Example Lane",
                city,
                weightKg = 2.5m,
            });
            if (created.StatusCode != HttpStatusCode.Created)
            {
                throw new InvalidOperationException($"Creating {trackingNumber} returned {(int)created.StatusCode}.");
            }
        }

        return admin;
    }

    [Theory]
    [InlineData("x' OR '1'='1")]
    [InlineData("x' OR 1=1 --")]
    [InlineData("Sydney' UNION SELECT * FROM Shipments --")]
    public async Task ListShipments_CityWithSqlInjectionPayload_MatchesNothing(string payload)
    {
        // Arrange
        var admin = await AdminWithTwoShipmentsAsync();

        // Act
        var response = await admin.GetAsync($"{Shipments}?city={Uri.EscapeDataString(payload)}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ListShipments_OrdinaryCity_StillFiltersToThatCity()
    {
        // Arrange
        var admin = await AdminWithTwoShipmentsAsync();

        // Act
        var response = await admin.GetAsync($"{Shipments}?city={Uri.EscapeDataString("Perth")}");

        // Assert
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal("APX-40000002", page.GetProperty("items")[0].GetProperty("trackingNumber").GetString());
    }
}
