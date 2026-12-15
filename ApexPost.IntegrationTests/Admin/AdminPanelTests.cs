extern alias admin;
using System.Net;
using System.Text.RegularExpressions;
using ApexPost.Testing.Api;
using ApexPost.Testing.Tracking;
using ApexPost.Tracking.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using AdminApi = admin::ApexPost.Admin.Api.AdminApi;
using AdminProgram = admin::Program;

namespace ApexPost.IntegrationTests.Admin;

/// <summary>
/// Part B end to end: the real admin panel, hosted in process, signing in and reading through the real API pipeline
/// (in-memory store and the <see cref="FakeStaff"/> accounts). The panel's HttpClient is pointed at the API test
/// server, so these tests prove it uses only the API. Pages are server-prerendered, so their HTML is checked directly.
/// </summary>
public sealed partial class AdminPanelTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly AdminFactory _admin;

    public AdminPanelTests()
    {
        var shipment = _api.Store.Seed(Make.Shipment("APX-10000001"));
        _api.Store.Seed(Make.Shipment("APX-10000002", city: "Perth"));
        _api.Store.SeedScan(TrackingScan.Record(
            Guid.NewGuid(), shipment.Id, ScanType.Pickup, Make.CourierId, "Sydney depot", TestTime.Start.AddMinutes(30),
            "Collected at the counter", "Ada Collector", TestTime.Start.AddMinutes(31)));
        _admin = new AdminFactory(_api);
    }

    public void Dispose()
    {
        _admin.Dispose();
        _api.Dispose();
    }

    private HttpClient Browser() => _admin.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = true,
    });

    private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient browser, string email, string password, string path = "/login")
    {
        var page = await browser.GetStringAsync(path);
        return await browser.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "login",
            ["__RequestVerificationToken"] = AntiforgeryToken(page),
            ["Input.Email"] = email,
            ["Input.Password"] = password,
        }));
    }

    private async Task<HttpClient> SignedInAsync(string email = FakeStaff.AdminEmail)
    {
        var browser = Browser();
        var response = await PostLoginAsync(browser, email, FakeStaff.Password);
        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            throw new InvalidOperationException($"Signing in as {email} returned {(int)response.StatusCode}, not a redirect.");
        }

        return browser;
    }

    /// <summary>Where a redirect goes, as a local path: Blazor writes absolute Location headers, cookie auth relative ones.</summary>
    private static string? RedirectTarget(HttpResponseMessage response)
    {
        var location = response.Headers.Location;
        if (location is null || !location.IsAbsoluteUri)
        {
            return location?.OriginalString;
        }

        Assert.Equal("localhost", location.Host);
        return location.PathAndQuery;
    }

    private static string AntiforgeryToken(string html) =>
        AntiforgeryPattern().Match(html) is { Success: true } match ? WebUtility.HtmlDecode(match.Groups[1].Value) : throw new InvalidOperationException("No antiforgery token in the page.");

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryPattern();

    [Fact]
    public async Task Dashboard_Anonymous_RedirectsToLoginWithReturnUrl()
    {
        // Act
        var response = await Browser().GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?ReturnUrl=%2F", response.Headers.Location?.PathAndQuery);
    }

    [Fact]
    public async Task Login_Administrator_SetsAStrictHttpOnlyCookieAndRedirectsHome()
    {
        // Arrange
        var browser = Browser();

        // Act
        var response = await PostLoginAsync(browser, FakeStaff.AdminEmail, FakeStaff.Password);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", RedirectTarget(response));
        var cookie = response.Headers.GetValues("Set-Cookie").Single(header => header.StartsWith("__Host-ApexPostAdmin=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("eyJ", cookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_WrongPassword_ShowsTheApiMessageAndNeverEchoesThePassword()
    {
        // Act
        var response = await PostLoginAsync(Browser(), FakeStaff.AdminEmail, "Wrong-Password-123");

        // Assert
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The email or password is incorrect.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Wrong-Password-123", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_CounterClerk_ShowsTheApis403Reason()
    {
        // Act
        var response = await PostLoginAsync(Browser(), FakeStaff.ClerkEmail, FakeStaff.Password);

        // Assert
        Assert.Contains("counter web app", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://evil.example/phish")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    public async Task Login_ExternalReturnUrl_RedirectsHomeInstead(string returnUrl)
    {
        // Arrange
        var path = "/login?ReturnUrl=" + Uri.EscapeDataString(returnUrl);

        // Act
        var response = await PostLoginAsync(Browser(), FakeStaff.AdminEmail, FakeStaff.Password, path);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", RedirectTarget(response));
    }

    [Fact]
    public async Task ShipmentList_SignedIn_ShowsShipmentsReadThroughTheApi()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var html = await browser.GetStringAsync("/shipments");

        // Assert
        Assert.Contains("APX-10000001", html, StringComparison.Ordinal);
        Assert.Contains("APX-10000002", html, StringComparison.Ordinal);
        Assert.Contains("2 shipments", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShipmentList_CityFilter_SendsTheFilterToTheApi()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var html = await browser.GetStringAsync("/shipments?city=Perth");

        // Assert
        Assert.Contains("APX-10000002", html, StringComparison.Ordinal);
        Assert.DoesNotContain("APX-10000001", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShipmentDetails_Admin_ShowsRecipientAndScanHistoryWithSignature()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var html = await browser.GetStringAsync("/shipments/APX-10000001");

        // Assert
        Assert.Contains("Mia Fictional", html, StringComparison.Ordinal);
        Assert.Contains("Sydney depot", html, StringComparison.Ordinal);
        Assert.Contains("Ada Collector", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShipmentDetails_Auditor_SeesTheScanWithoutSignatureOrNotes()
    {
        // Arrange
        var browser = await SignedInAsync(FakeStaff.AuditorEmail);

        // Act
        var html = await browser.GetStringAsync("/shipments/APX-10000001");

        // Assert
        Assert.Contains("Sydney depot", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Ada Collector", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Collected at the counter", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShipmentDetails_UnknownTrackingNumber_ShowsNotFound()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var html = await browser.GetStringAsync("/shipments/APX-99999999");

        // Assert
        Assert.Contains("APX-99999999</span> was not found", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NewShipmentPage_Auditor_IsSentToAccessDenied()
    {
        // Arrange
        var browser = await SignedInAsync(FakeStaff.AuditorEmail);

        // Act
        var response = await browser.GetAsync("/shipments/new");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/access-denied", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnyPage_AfterTheTokenExpires_RedirectsToLogin()
    {
        // Arrange
        var browser = await SignedInAsync();
        _admin.Clock.Advance(TimeSpan.FromMinutes(31));

        // Act
        var response = await browser.GetAsync("/shipments");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/login", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_WithAntiforgeryToken_ClearsTheCookieAndProtectsPagesAgain()
    {
        // Arrange
        var browser = await SignedInAsync();
        var home = await browser.GetStringAsync("/");

        // Act
        var response = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AntiforgeryToken(home),
            ["reason"] = "signed-out",
        }));
        var after = await browser.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?reason=signed-out", RedirectTarget(response));
        Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
        Assert.StartsWith("/login", after.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_WithoutAntiforgeryToken_IsRefused()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var response = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["reason"] = "signed-out" }));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginPage_AnyResponse_CarriesAStrictContentSecurityPolicy()
    {
        // Act
        var response = await Browser().GetAsync("/login");

        // Assert
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public void AdminAssembly_References_NoDatabaseOrInfrastructure()
    {
        // Act
        var references = typeof(AdminProgram).Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToList();

        // Assert
        Assert.Contains("ApexPost.Client", references);
        Assert.DoesNotContain(references, name => name!.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, name => name is "ApexPost.Infrastructure" or "ApexPost.Tracking.Infrastructure" or "Microsoft.Data.SqlClient");
    }

    /// <summary>The admin panel with its API client sent to the API test server and a clock the tests can move.</summary>
    private sealed class AdminFactory(ApiFactory api) : WebApplicationFactory<AdminProgram>
    {
        public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            // The API only accepts its own host names (AllowedHosts), so the test server is addressed as localhost too.
            builder.UseSetting("ApexPostApi:BaseUrl", "https://localhost/");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient(AdminApi.ClientName).ConfigurePrimaryHttpMessageHandler(() => api.Server.CreateHandler());
                services.AddSingleton<TimeProvider>(Clock);
            });
        }
    }
}
