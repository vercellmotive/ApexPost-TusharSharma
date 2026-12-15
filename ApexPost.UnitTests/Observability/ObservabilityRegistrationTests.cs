using System.Diagnostics;
using System.Security.Claims;
using ApexPost.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog.Events;

namespace ApexPost.UnitTests.Observability;

/// <summary>
/// A5: the shared logging and telemetry set-up: OTLP export when an endpoint is configured, the level of each request
/// log line, the user fields every line carries, and the correlation id.
/// </summary>
public sealed class ObservabilityRegistrationTests
{
    [Fact]
    public async Task AddApexPostObservability_OtlpEndpointConfigured_BuildsTracingMetricsAndLoggingWithTheExporter()
    {
        // Nothing listens on this port; the exporters only connect when they have something to send.
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[ObservabilityRegistration.OtlpEndpointSetting] = "http://127.0.0.1:4317";

        // Act
        builder.AddApexPostObservability("ApexPost.Tests");
        await using var app = builder.Build();

        // Assert
        Assert.NotNull(app.Services.GetService<TracerProvider>());
        Assert.NotNull(app.Services.GetService<MeterProvider>());
        Assert.NotNull(app.Services.GetService<Serilog.ILogger>());
    }

    [Fact]
    public async Task AddApexPostObservability_EndpointNotAUrl_RunsWithoutExporting()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[ObservabilityRegistration.OtlpEndpointSetting] = "not a url";

        // Act
        builder.AddApexPostObservability("ApexPost.Tests");
        await using var app = builder.Build();

        // Assert
        Assert.NotNull(app.Services.GetService<TracerProvider>());
    }

    [Theory]
    [InlineData("/api/v2/shipments", 200, false, LogEventLevel.Information)]
    [InlineData("/api/v2/shipments", 503, false, LogEventLevel.Error)]
    [InlineData("/api/v2/shipments", 200, true, LogEventLevel.Error)]
    [InlineData("/_framework/blazor.web.js", 200, false, LogEventLevel.Verbose)]
    [InlineData("/_blazor/negotiate", 200, false, LogEventLevel.Verbose)]
    [InlineData("/_content/app.css", 200, false, LogEventLevel.Verbose)]
    [InlineData("/lib/bootstrap/dist/css/bootstrap.min.css", 200, false, LogEventLevel.Verbose)]
    [InlineData("/css/site.css", 200, false, LogEventLevel.Verbose)]
    [InlineData("/js/site.js", 200, false, LogEventLevel.Verbose)]
    [InlineData("/favicon.ico", 200, false, LogEventLevel.Verbose)]
    public void RequestLevel_PathStatusAndException_PickTheLevel(string path, int status, bool failed, LogEventLevel expected)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.StatusCode = status;

        // Act
        var level = ObservabilityRegistration.RequestLevel(context, 5, failed ? new InvalidOperationException("boom") : null);

        // Assert
        Assert.Equal(expected, level);
    }

    [Theory]
    [InlineData(null, null, "anonymous")]
    [InlineData("sub", "STF015", "STF015")]
    [InlineData("StaffId", "STF009", "STF009")]
    [InlineData(ClaimTypes.NameIdentifier, "user-7", "user-7")]
    [InlineData("email", "x@apexpost.example", "unknown")]
    public void UserId_Claims_PicksTheStaffIdentifier(string? claimType, string? value, string expected)
    {
        // Arrange
        var identity = claimType is null ? new ClaimsIdentity() : new ClaimsIdentity([new Claim(claimType, value!)], "test");

        // Act
        var userId = ObservabilityRegistration.UserId(new ClaimsPrincipal(identity));

        // Assert
        Assert.Equal(expected, userId);
    }

    [Fact]
    public void Roles_EveryRoleClaimType_AreJoinedOnce()
    {
        // Arrange
        var identity = new ClaimsIdentity(
            [new Claim("role", "Admin"), new Claim("Role", "Auditor"), new Claim(ClaimTypes.Role, "Admin"), new Claim("sub", "STF015")], "test");

        // Act
        var roles = ObservabilityRegistration.Roles(new ClaimsPrincipal(identity));

        // Assert
        Assert.Equal("Admin,Auditor", roles);
    }

    [Theory]
    [InlineData("order-42_A", true)]
    [InlineData("", false)]
    [InlineData("has space", false)]
    [InlineData("<script>", false)]
    public void IsSafe_CallerCorrelationId_AcceptsOnlyShortPlainIds(string value, bool expected)
    {
        // Act
        var safe = CorrelationIdMiddleware.IsSafe(value);

        // Assert
        Assert.Equal(expected, safe);
    }

    [Fact]
    public void IsSafe_LongerThan64Characters_IsRejected()
    {
        // Act
        var safe = CorrelationIdMiddleware.IsSafe(new string('a', 65));

        // Assert
        Assert.False(safe);
    }

    [Fact]
    public async Task CorrelationId_SafeCallerValue_IsKept()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "caller-123";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        Assert.Equal("caller-123", context.Items[CorrelationIdMiddleware.ItemKey]);
    }

    [Fact]
    public async Task CorrelationId_UnsafeCallerValueInsideATrace_UsesTheTraceId()
    {
        // Arrange
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "<script>";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        Assert.Equal(activity.TraceId.ToHexString(), context.Items[CorrelationIdMiddleware.ItemKey]);
    }

    [Fact]
    public async Task CorrelationId_NoCallerValueAndNoTrace_UsesTheRequestTraceIdentifier()
    {
        // Arrange
        var previous = Activity.Current;
        Activity.Current = null;
        var context = new DefaultHttpContext { TraceIdentifier = "0HN-request-1" };
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        try
        {
            // Act
            await middleware.InvokeAsync(context);
        }
        finally
        {
            Activity.Current = previous;
        }

        // Assert
        Assert.Equal("0HN-request-1", context.Items[CorrelationIdMiddleware.ItemKey]);
    }
}
