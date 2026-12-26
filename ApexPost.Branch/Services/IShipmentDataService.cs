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

    /// <summary>
    /// The session is over: signed out, or a signed-in call got a 401. It is already cleared when this is raised, and the
    /// argument is true when it expired.
    /// </summary>
    event Action<bool>? SessionEnded;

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

    Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request);

    Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request);

    Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status);

    Task DeleteShipmentAsync(string trackingNumber);
}
