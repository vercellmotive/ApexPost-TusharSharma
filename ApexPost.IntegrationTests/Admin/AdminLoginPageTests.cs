using System.Net;

namespace ApexPost.IntegrationTests.Admin;

/// <summary>Part B (B1): what the login page does for each reason it is opened with, and for a user already signed in.</summary>
public sealed partial class AdminPanelTests
{
    [Fact]
    public async Task LoginPage_AfterSignOut_SaysSo()
    {
        // Act
        var html = await Browser().GetStringAsync("/login?reason=signed-out");

        // Assert
        Assert.Contains("You have signed out.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("session-expired", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoginPage_SessionExpiredWhileSignedIn_ForgetsTheCookieAndSaysWhy()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var response = await browser.GetAsync("/login?reason=expired");
        var afterwards = await browser.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Your session has expired.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var cleared = response.Headers.GetValues("Set-Cookie").Single(header => header.StartsWith("__Host-ApexPostAdmin=", StringComparison.Ordinal));
        Assert.Contains("expires=Thu, 01 Jan 1970", cleared, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Redirect, afterwards.StatusCode);
    }

    [Fact]
    public async Task LoginPage_AlreadySignedIn_GoesStraightToTheReturnUrl()
    {
        // Arrange
        var browser = await SignedInAsync();

        // Act
        var response = await browser.GetAsync("/login?ReturnUrl=%2Fshipments");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/shipments", RedirectTarget(response));
    }
}
