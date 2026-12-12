using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using ApexPost.Testing.Tracking;
using ApexPost.Testing.Api;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// The OpenAPI documents the API serves must match the contracts committed in /contracts. A change to the API that
/// changes a contract fails here until the contract file is updated on purpose, and VERSIONING.md says whether the
/// change is breaking. To update the files, run the tests with APEXPOST_UPDATE_CONTRACTS=1.
/// </summary>
public sealed class ContractTests : IDisposable
{
    private readonly ApiFactory _development = new("Development");

    public void Dispose() => _development.Dispose();

    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task ServedDocument_ComparedWithContractsFolder_MatchesCommittedContract(string version)
    {
        // Arrange
        var served = await _development.CreateAnonymousClient().GetStringAsync($"/openapi/{version}.json");
        var path = Path.Combine(RepositoryRoot(), "contracts", $"{version}.json");

        // Act
        if (Environment.GetEnvironmentVariable("APEXPOST_UPDATE_CONTRACTS") == "1")
        {
            await File.WriteAllTextAsync(path, Pretty(served) + "\n");
        }

        // Assert
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(served), JsonNode.Parse(await File.ReadAllTextAsync(path))),
            $"/openapi/{version}.json differs from contracts/{version}.json. If the change is intended, update the contract and VERSIONING.md.");
    }

    /// <summary>
    /// Week 6 regression test (DEBUGGING-LOG investigation 1): a multi-line XML comment must not carry the source file's
    /// "\r\n" into the document, or the contract differs between Windows and Linux checkouts.
    /// </summary>
    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task ServedDocument_AnyCheckoutLineEndings_HasNoCarriageReturns(string version)
    {
        // Arrange
        var client = _development.CreateAnonymousClient();

        // Act
        var served = await client.GetStringAsync($"/openapi/{version}.json");
        var texts = JsonNode.Parse(served)!.ToJsonString();

        // Assert
        Assert.DoesNotContain("\\r", texts, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApiDocuments_BothVersions_AreTitledVersionedAndV1Deprecated()
    {
        // Arrange
        var client = _development.CreateClient();

        // Act
        var v1 = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json"))!;
        var v2 = JsonNode.Parse(await client.GetStringAsync("/openapi/v2.json"))!;

        // Assert
        Assert.Equal("ApexPost Logistics API", (string?)v1["info"]!["title"]);
        Assert.Equal("v2", (string?)v2["info"]!["version"]);
        Assert.EndsWith(".example", (string?)v2["info"]!["contact"]!["email"]);
        Assert.All(Operations(v1), operation => Assert.True((bool?)operation["deprecated"]));
        Assert.All(Operations(v2), operation => Assert.Null(operation["deprecated"]));
        Assert.All(Operations(v2), operation => Assert.False(string.IsNullOrEmpty((string?)operation["operationId"])));
        Assert.Equal(
            // Week 6 added SignIn (POST /api/v2/auth/token), for the admin panel.
            ["CreateShipment", "DeleteShipment", "GetPartnerShipment", "GetShipment", "ListScans", "ListShipments", "SignIn", "UpdateShipment", "UpdateShipmentStatus", "UploadScans"],
            Operations(v2).Select(operation => (string)operation["operationId"]!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task OpenApiOperations_Every_DeclaresErrorResponsesAndTag()
    {
        // Arrange
        var client = _development.CreateClient();

        // Act
        var v2 = JsonNode.Parse(await client.GetStringAsync("/openapi/v2.json"))!;

        // Assert
        foreach (var operation in Operations(v2))
        {
            var codes = operation["responses"]!.AsObject().Select(response => response.Key).ToList();
            Assert.Contains("500", codes);
            Assert.Contains("401", codes);
            Assert.Contains(codes, code => code is "200" or "201" or "204");
            Assert.Contains((string)operation["tags"]![0]!, new[] { "Shipments", "Scans", "Partner", "Authentication" });
            Assert.False(string.IsNullOrEmpty((string?)operation["summary"]));
        }
    }

    [Fact]
    public async Task OpenApiV2_SecuritySchemes_DeclaresAndUsesBearerAndApiKey()
    {
        // Arrange
        var client = _development.CreateClient();

        // Act
        var v2 = JsonNode.Parse(await client.GetStringAsync("/openapi/v2.json"))!;

        // Assert
        var schemes = v2["components"]!["securitySchemes"]!;
        Assert.Equal("bearer", (string?)schemes["Bearer"]!["scheme"]);
        Assert.Equal("X-Api-Key", (string?)schemes["ApiKey"]!["name"]);
        var partner = v2["paths"]!["/api/v2/partner/shipments/{trackingNumber}"]!["get"]!;
        Assert.NotNull(partner["security"]![0]!["ApiKey"]);
        Assert.NotNull(v2["paths"]!["/api/v2/shipments"]!["get"]!["security"]![0]!["Bearer"]);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/openapi/v2.json")]
    [InlineData("/swagger/index.html")]
    public async Task OpenApiAndSwaggerUi_OutsideDevelopment_AreNotServed(string path)
    {
        // Arrange
        using var production = new ApiFactory("Production");

        // Act
        var inDevelopment = await _development.CreateClient().GetAsync(path);
        var inProduction = await production.CreateClient().GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.OK, inDevelopment.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inProduction.StatusCode);
    }

    private static IEnumerable<JsonNode> Operations(JsonNode document) =>
        document["paths"]!.AsObject().SelectMany(path => path.Value!.AsObject().Select(operation => operation.Value!));

    private static string Pretty(string json) =>
        JsonNode.Parse(json)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ApexPost.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not find the repository root.");
    }
}
