using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Security;
using ApexPost.Testing.Api;
using ApexPost.Testing.Tracking;
using Microsoft.AspNetCore.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using static ApexPost.IntegrationTests.Api.ShipmentEndpointTests;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// Week 6: POST /api/v2/auth/token, the staff sign-in the admin panel uses. The accounts are in
/// <see cref="FakeStaff"/>, with real PBKDF2 hashes.
/// </summary>
public sealed class SignInTests : IDisposable
{
    private const string SignIn = "/api/v2/auth/token";
    private const string Shipment = "/api/v2/shipments/APX-10000001";
    private readonly ApiFactory _factory = new();

    public SignInTests() => _factory.Store.Seed(Make.Shipment("APX-10000001"));

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> SignInAs(string email, string? password = null) =>
        _factory.CreateAnonymousClient().PostAsJsonAsync(SignIn, new { email, password = password ?? FakeStaff.Password });

    [Fact]
    public async Task SignIn_Administrator_ReturnsShortLivedAdminTokenWithoutPersonalData()
    {
        // Act
        var response = await SignInAs(FakeStaff.AdminEmail);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.Equal(["Admin"], body.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
        Assert.Equal("Ada Testadmin", body.GetProperty("displayName").GetString());

        var token = new JsonWebToken(body.GetProperty("accessToken").GetString());
        Assert.Equal("STF901", token.Subject);
        Assert.Equal("Admin", token.GetClaim(ApexPostRoles.RoleClaim).Value);
        Assert.InRange(token.ValidTo - DateTime.UtcNow, TimeSpan.FromMinutes(29), TimeSpan.FromMinutes(31));
        Assert.DoesNotContain(token.Claims, claim => claim.Value.Contains("apexpost.example", StringComparison.Ordinal) || claim.Value.Contains("Ada", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SignIn_AdministratorToken_CanDeleteAShipment()
    {
        // Arrange
        var body = await (await SignInAs(FakeStaff.AdminEmail)).Content.ReadFromJsonAsync<JsonElement>();
        var admin = _factory.CreateClient(body.GetProperty("accessToken").GetString()!);

        // Act
        var response = await admin.DeleteAsync(Shipment);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task SignIn_AuditorToken_ReadsButCannotChangeAnything()
    {
        // Arrange
        var body = await (await SignInAs(FakeStaff.AuditorEmail)).Content.ReadFromJsonAsync<JsonElement>();
        var auditor = _factory.CreateClient(body.GetProperty("accessToken").GetString()!);

        // Act
        var read = await auditor.GetAsync(Shipment);
        var delete = await auditor.DeleteAsync(Shipment);

        // Assert
        Assert.Equal(["Auditor"], body.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        await ReadProblem(delete, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SignIn_CounterClerk_Returns403ProblemDetails()
    {
        // Act
        var response = await SignInAs(FakeStaff.ClerkEmail);

        // Assert
        var problem = await ReadProblem(response, HttpStatusCode.Forbidden);
        Assert.Contains("counter web app", problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData(FakeStaff.AdminEmail, false)]
    [InlineData("nobody@apexpost.example", true)]
    [InlineData(FakeStaff.InactiveAdminEmail, true)]
    public async Task SignIn_WrongPasswordUnknownEmailOrDeactivated_Returns401WithTheSameMessage(string email, bool rightPassword)
    {
        // Arrange
        var password = rightPassword ? FakeStaff.Password : "Wrong-" + FakeStaff.Password;

        // Act
        var response = await SignInAs(email, password);

        // Assert
        var problem = await ReadProblem(response, HttpStatusCode.Unauthorized);
        Assert.Equal("The email or password is incorrect.", problem.GetProperty("detail").GetString());
        Assert.DoesNotContain(password, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignIn_MissingPasswordAndBadEmail_Returns400WithBothFields()
    {
        // Act
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync(SignIn, new { email = "not-an-email" });

        // Assert
        var errors = await ReadValidationErrors(response);
        Assert.Contains("email", errors.Keys);
        Assert.Contains("password", errors.Keys);
    }

    [Fact]
    public async Task SignIn_MoreAttemptsThanTheLimit_Returns429()
    {
        // Arrange
        using var limited = _factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:SignInPerMinute", "2"));
        var client = limited.CreateClient();
        var wrong = new { email = FakeStaff.AdminEmail, password = "Wrong-Password-123" };
        await client.PostAsJsonAsync(SignIn, wrong);
        await client.PostAsJsonAsync(SignIn, wrong);

        // Act
        var third = await client.PostAsJsonAsync(SignIn, wrong);

        // Assert
        await ReadProblem(third, HttpStatusCode.TooManyRequests);
        Assert.True(third.Headers.Contains("Retry-After"));
    }
}
