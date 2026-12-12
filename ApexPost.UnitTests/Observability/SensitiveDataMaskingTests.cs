using ApexPost.Observability;
using ApexPost.Testing.Observability;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Context;

namespace ApexPost.UnitTests.Observability;

/// <summary>
/// A5: the logging pipeline every app uses never writes a secret or personal data, whichever way a developer logs it.
/// The logger is built by the same <see cref="ObservabilityRegistration.ConfigureLogger"/> the apps call.
/// </summary>
public sealed class SensitiveDataMaskingTests : IDisposable
{
    private const string Jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJTVEY5MDEiLCJyb2xlIjoiQWRtaW4ifQ.c2lnbmF0dXJlLXBhcnQ";
    private readonly CapturingSink _sink = new();
    private readonly Serilog.Core.Logger _logger;

    public SensitiveDataMaskingTests()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Serilog:MinimumLevel:Default"] = "Verbose",
        }).Build();
        _logger = ObservabilityRegistration.ConfigureLogger(new LoggerConfiguration(), configuration, services: null, "ApexPost.Tests")
            .WriteTo.Sink(_sink)
            .CreateLogger();
    }

    public void Dispose() => _logger.Dispose();

    [Fact]
    public void Log_PasswordAndEmailAsTemplateProperties_AreMasked()
    {
        // Act
        _logger.Information("Sign-in for {Email} with {Password}", "ada@apexpost.example", "Hunter2-Secret!");

        // Assert
        var json = _sink.AllAsJson();
        Assert.DoesNotContain("ada@apexpost.example", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Hunter2-Secret!", json, StringComparison.Ordinal);
        Assert.Contains(SensitiveData.Mask, json, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_DestructuredRequest_MasksRecipientButKeepsTrackingNumber()
    {
        // Arrange
        var request = new ApexPost.Api.Contracts.CreateShipmentRequest
        {
            TrackingNumber = "APX-12345678",
            OriginBranchCode = "B001",
            RecipientName = "Mia Fictional",
            RecipientPhone = "+61 2 5550 1234",
            RecipientAddress = "12 Example Lane",
            City = "Sydney",
            WeightKg = 2.5m,
        };

        // Act
        _logger.Information("Creating {@Request}", request);

        // Assert
        var json = _sink.AllAsJson();
        Assert.Contains("APX-12345678", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Mia Fictional", json, StringComparison.Ordinal);
        Assert.DoesNotContain("5550 1234", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Example Lane", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_AnonymousObjectWithApiKeyAndToken_AreMasked()
    {
        // Act
        _logger.Information("Partner call {@Call}", new { Partner = "DemoPartner", ApiKey = "pk-0123456789abcdef0123456789", AccessToken = Jwt });

        // Assert
        var json = _sink.AllAsJson();
        Assert.Contains("DemoPartner", json, StringComparison.Ordinal);
        Assert.DoesNotContain("pk-0123456789abcdef", json, StringComparison.Ordinal);
        Assert.DoesNotContain(Jwt, json, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_BearerTokenInsideFreeText_IsScrubbed()
    {
        // Act
        _logger.Warning("Upstream said {Reply}", $"401 for request with header Authorization: Bearer {Jwt}");

        // Assert
        var json = _sink.AllAsJson();
        Assert.DoesNotContain(Jwt, json, StringComparison.Ordinal);
        Assert.Contains("401 for request", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_SensitivePropertyPushedOnTheLogContext_IsMasked()
    {
        // Act
        using (LogContext.PushProperty("RecipientSignatureName", "Zelda Fictionalperson"))
        {
            _logger.Information("Scan stored");
        }

        // Assert
        Assert.DoesNotContain("Zelda", _sink.AllAsJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void Log_StaffIdAndTrackingNumber_StayVisibleForDiagnosis()
    {
        // Act
        _logger.Information("Staff {StaffId} deleted {TrackingNumber}", "STF901", "APX-10000001");

        // Assert
        var json = _sink.AllAsJson();
        Assert.Contains("STF901", json, StringComparison.Ordinal);
        Assert.Contains("APX-10000001", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_ServerListeningAddress_StaysVisible()
    {
        // Act
        _logger.Information("Now listening on: {address}", "https://localhost:7180");

        // Assert
        Assert.Contains("https://localhost:7180", _sink.AllAsJson(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("12 Example Lane, Sydney")]
    [InlineData("203.0.113.7")]
    public void Log_AddressThatIsNotAServerUrl_IsMasked(string address)
    {
        // Act
        _logger.Information("Delivered to {Address}", address);

        // Assert
        Assert.DoesNotContain(address, _sink.AllAsJson(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Password", true)]
    [InlineData("access_token", true)]
    [InlineData("X-Api-Key", true)]
    [InlineData("RecipientPhone", true)]
    [InlineData("ConnectionString", true)]
    [InlineData("TrackingNumber", false)]
    [InlineData("StaffId", false)]
    [InlineData("StatusCode", false)]
    public void IsSensitiveName_Name_MatchesTheNeverLoggedList(string name, bool expected)
    {
        // Act
        var sensitive = SensitiveData.IsSensitiveName(name);

        // Assert
        Assert.Equal(expected, sensitive);
    }
}
