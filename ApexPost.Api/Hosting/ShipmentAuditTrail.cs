using ApexPost.Tracking.Application;

namespace ApexPost.Api.Hosting;

// !!! DELIBERATE MEMORY LEAK - week6-debug-repro branch only, never merged (DEBUGGING-LOG investigation 3) !!!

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
/// A per-request audit trail of the shipments a request touched. Scoped: one per request. It subscribes to the
/// singleton notifier in its constructor and never unsubscribes, so the notifier's event keeps every instance, and
/// everything it references (the request's shipment service, store and DbContext), alive for the life of the process.
/// </summary>
public sealed class ShipmentAuditTrail
{
    private readonly IShipmentService _shipments;
    private readonly List<string> _touched = [];

    /// <summary>Subscribes to the notifier, and never unsubscribes: the leak.</summary>
    public ShipmentAuditTrail(ShipmentActivityNotifier notifier, IShipmentService shipments)
    {
        _shipments = shipments;
        notifier.ShipmentTouched += OnTouched;
    }

    /// <summary>The tracking numbers this request touched.</summary>
    public IReadOnlyList<string> Touched => _touched;

    /// <summary>The request's shipment service, which the leak keeps alive with its store and DbContext.</summary>
    public IShipmentService Service => _shipments;

    private void OnTouched(object? sender, string trackingNumber) => _touched.Add(trackingNumber);
}
