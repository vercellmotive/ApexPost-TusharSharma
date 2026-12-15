extern alias admin;
using System.Diagnostics;
using Bunit;
using Microsoft.AspNetCore.Http;
using ErrorPage = admin::ApexPost.Admin.Components.Pages.Error;

namespace ApexPost.UnitTests.Admin;

/// <summary>Part B (B3): the panel's error page names the request to quote, and shows nothing else about the failure.</summary>
public sealed class AdminErrorPageTests : BunitContext
{
    [Fact]
    public void ErrorPage_InsideATrace_ShowsTheTraceAsTheRequestId()
    {
        // Arrange
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();

        // Act
        var page = Render<ErrorPage>();

        // Assert
        Assert.Equal(activity.Id, page.Find("code").TextContent);
    }

    [Fact]
    public void ErrorPage_NoTrace_ShowsTheRequestTraceIdentifier()
    {
        // Arrange
        var previous = Activity.Current;
        Activity.Current = null;
        var context = new DefaultHttpContext { TraceIdentifier = "0HN-request-9" };

        try
        {
            // Act
            var page = Render<ErrorPage>(parameters => parameters.AddCascadingValue(context));

            // Assert
            Assert.Equal("0HN-request-9", page.Find("code").TextContent);
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    [Fact]
    public void ErrorPage_NothingToQuote_ShowsNoRequestId()
    {
        // Arrange
        var previous = Activity.Current;
        Activity.Current = null;

        try
        {
            // Act
            var page = Render<ErrorPage>();

            // Assert
            Assert.Empty(page.FindAll("code"));
            Assert.Contains("An error occurred while processing your request.", page.Markup, StringComparison.Ordinal);
        }
        finally
        {
            Activity.Current = previous;
        }
    }
}
