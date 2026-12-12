using ApexPost.Api.Hosting;
using ApexPost.Tracking.Application;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace ApexPost.UnitTests.Api;

/// <summary>
/// DEBUGGING-LOG investigation 3 (week6-debug-repro): the regression test for the event handler leak. Before the fix the
/// notifier kept one handler per request scope that had ever used the audit trail.
/// </summary>
public sealed class AuditTrailLeakTests
{
    [Fact]
    public void RequestScopes_ThousandRequestsEnded_LeaveNoSubscribersOnTheSingleton()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<ShipmentActivityNotifier>();
        services.AddScoped(_ => Mock.Of<IShipmentService>());
        services.AddScoped<ShipmentAuditTrail>();
        using var provider = services.BuildServiceProvider();
        var notifier = provider.GetRequiredService<ShipmentActivityNotifier>();

        // Act
        for (var request = 0; request < 1000; request++)
        {
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<ShipmentAuditTrail>();
            notifier.Touch("APX-10000001");
        }

        // Assert
        Assert.Equal(0, notifier.SubscriberCount);
    }

    [Fact]
    public void AuditTrail_DuringItsRequest_SeesTheShipmentsTouched()
    {
        // Arrange
        var notifier = new ShipmentActivityNotifier();
        using var trail = new ShipmentAuditTrail(notifier, Mock.Of<IShipmentService>());

        // Act
        notifier.Touch("APX-10000001");

        // Assert
        Assert.Equal(["APX-10000001"], trail.Touched);
        Assert.Equal(1, notifier.SubscriberCount);
    }
}
