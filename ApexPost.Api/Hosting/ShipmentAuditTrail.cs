using ApexPost.Tracking.Application;

namespace ApexPost.Api.Hosting;

// week6-debug-repro branch only, never merged (DEBUGGING-LOG investigation 3). The leak is fixed below: the scoped
// audit trail unsubscribes when the request's scope disposes it.

/// <summary>Raised whenever a shipment is read or changed. A singleton: one per process.</summary>
public sealed class ShipmentActivityNotifier
{
    /// <summary>Raised with the tracking number.</summary>
    public event EventHandler<string>? ShipmentTouched;

    /// <summary>How many handlers are attached. A healthy app has none between requests.</summary>
    public int SubscriberCount => ShipmentTouched?.GetInvocationList().Length ?? 0;

    /// <summary>Raises the event.</summary>
    public void Touch(string trackingNumber) => ShipmentTouched?.Invoke(this, trackingNumber);
}

/// <summary>
/// A per-request audit trail of the shipments a request touched. Scoped: one per request. Before the fix it subscribed
/// to the singleton notifier and never unsubscribed, so the notifier's event kept every instance, and the request's
/// shipment service, store and DbContext, alive for the life of the process. The request scope disposes scoped
/// services, so unsubscribing in Dispose releases them at the end of each request.
/// </summary>
public sealed class ShipmentAuditTrail : IDisposable
{
    private readonly ShipmentActivityNotifier _notifier;
    private readonly IShipmentService _shipments;
    private readonly List<string> _touched = [];

    /// <summary>Subscribes to the notifier for the length of the request.</summary>
    public ShipmentAuditTrail(ShipmentActivityNotifier notifier, IShipmentService shipments)
    {
        _notifier = notifier;
        _shipments = shipments;
        _notifier.ShipmentTouched += OnTouched;
    }

    /// <summary>Unsubscribes, so the singleton no longer references this request's objects.</summary>
    public void Dispose() => _notifier.ShipmentTouched -= OnTouched;

    /// <summary>The tracking numbers this request touched.</summary>
    public IReadOnlyList<string> Touched => _touched;

    /// <summary>The request's shipment service, which the leak keeps alive with its store and DbContext.</summary>
    public IShipmentService Service => _shipments;

    private void OnTouched(object? sender, string trackingNumber) => _touched.Add(trackingNumber);
}
