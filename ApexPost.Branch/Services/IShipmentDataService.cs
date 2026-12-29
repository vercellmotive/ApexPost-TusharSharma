using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Everything the app can ask of the back end. Only ViewModels use it. It returns the Week 4 typed client's own types,
/// so the sample data and the live API have the same shapes, and every failure is a <see cref="DataServiceException"/>.
/// </summary>
public interface IShipmentDataService
{
    /// <summary>Where the data comes from, for the Settings page.</summary>
    string Source { get; }

    /// <summary>The signed-in member of staff, or null.</summary>
    StaffSession? Session { get; }

    /// <summary>True when the last session ended because it expired, so the sign-in page can say why the person is back there.</summary>
    bool HasExpired { get; }

    /// <summary>Somebody has signed in, and <see cref="Session"/> says who.</summary>
    event Action? SessionStarted;

    /// <summary>
    /// The session is over: signed out, or a signed-in call got a 401. It is already cleared when this is raised.
    /// </summary>
    event Action? SessionEnded;

    Task SignInAsync(string email, string password);

    /// <summary>Forgets the session. The API has no sign-out endpoint: the token simply is not sent again.</summary>
    void SignOut();

    Task<DashboardSummary> GetDashboardAsync();

    Task<PagedResponseOfShipmentResponse> GetShipmentsAsync(ShipmentQuery query);

    Task<ShipmentResponse> GetShipmentAsync(string trackingNumber);

    /// <summary>The shipment, or null when none has this number. For a scan, where that is an answer and not a failure.</summary>
    Task<ShipmentResponse?> FindShipmentAsync(string trackingNumber);

    /// <summary>The scan history, oldest first.</summary>
    Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber);

    /// <summary>The branch codes to offer for a new shipment.</summary>
    Task<IReadOnlyList<string>> GetBranchCodesAsync();

    /// <exception cref="OperationCanceledException">It was cancelled before the answer came. The shipment may exist all the same.</exception>
    Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default);

    Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request);

    Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status);

    Task DeleteShipmentAsync(string trackingNumber);
}
