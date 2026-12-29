using System.Globalization;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Week 7's data service: fictional shipments and scans in memory, in the API's own shapes, so every screen could be
/// built before the app talked to the API. It also gives the API's refusals (a duplicate, a role, a status), so each
/// message could be seen without a server. Nothing outside App knows which of the two services is in use.
/// </summary>
public sealed class InMemoryShipmentDataService : IShipmentDataService
{
    private static readonly string[] Cities = ["Sydney", "Melbourne", "Brisbane", "Perth", "Adelaide", "Hobart"];
    private static readonly string[] Branches = ["B001", "B002", "B003"];

    private readonly List<ShipmentResponse> _shipments = [];
    private readonly Dictionary<string, List<ScanResponse>> _scans = [];

    public InMemoryShipmentDataService()
    {
        var statuses = Enum.GetValues<ShipmentStatus>();
        for (var index = 0; index < 24; index++)
        {
            Add(index, statuses[index % statuses.Length]);
        }
    }

    public string Source => "Sample data (no API)";

    public StaffSession? Session { get; private set; }

    /// <summary>A session of the sample data does not expire.</summary>
    public bool HasExpired => false;

    public event Action? SessionStarted;

    public event Action? SessionEnded;

    /// <summary>Any address and password sign in. "auditor@..." gets the read-only role, and the password "wrong" is refused.</summary>
    public Task SignInAsync(string email, string password) => AnswerAsync(() =>
    {
        if (password == "wrong")
        {
            throw new DataServiceException(ServiceErrorKind.WrongCredentials, "The email or password is incorrect.");
        }

        var role = email.StartsWith("auditor", StringComparison.OrdinalIgnoreCase) ? "Auditor" : "Admin";
        Session = new StaffSession($"Sample {role}", email, role, DateTimeOffset.UtcNow.AddMinutes(30));
        SessionStarted?.Invoke();
        return true;
    });

    public void SignOut()
    {
        Session = null;
        SessionEnded?.Invoke();
    }

    public Task<DashboardSummary> GetDashboardAsync() => AnswerAsync(() => new DashboardSummary(
        _shipments.Count(shipment => shipment.CreatedAtUtc.LocalDateTime >= DateTime.Today),
        Count(ShipmentStatus.Created),
        Count(ShipmentStatus.InTransit),
        Count(ShipmentStatus.OutForDelivery),
        Count(ShipmentStatus.Delivered),
        Count(ShipmentStatus.Failed),
        NewestFirst().Take(5).ToList()));

    public Task<PagedResponseOfShipmentResponse> GetShipmentsAsync(ShipmentQuery query) => AnswerAsync(() =>
    {
        var matches = NewestFirst()
            .Where(shipment => query.Status is null || shipment.Status == query.Status)
            .Where(shipment => string.IsNullOrWhiteSpace(query.Search)
                || shipment.Recipient.City.Equals(query.Search.Trim(), StringComparison.OrdinalIgnoreCase)
                || shipment.TrackingNumber.Equals(query.Search.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        return new PagedResponseOfShipmentResponse
        {
            Items = [.. matches.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)],
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = matches.Count,
            TotalPages = (matches.Count + query.PageSize - 1) / query.PageSize,
        };
    });

    public Task<ShipmentResponse> GetShipmentAsync(string trackingNumber) => AnswerAsync(() => Find(trackingNumber));

    public Task<ShipmentResponse?> FindShipmentAsync(string trackingNumber) =>
        AnswerAsync(() => _shipments.Find(shipment => shipment.TrackingNumber == trackingNumber));

    public Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber) =>
        AnswerAsync<IReadOnlyList<ScanResponse>>(() => _scans.GetValueOrDefault(Find(trackingNumber).TrackingNumber, []));

    public Task<IReadOnlyList<string>> GetBranchCodesAsync() => AnswerAsync<IReadOnlyList<string>>(() => Branches);

    public Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default) => AnswerAsync(() =>
    {
        cancellationToken.ThrowIfCancellationRequested();
        RequireAdmin();
        RequireWeight(request.WeightKg);
        if (_shipments.Exists(shipment => shipment.TrackingNumber == request.TrackingNumber))
        {
            throw new DataServiceException(ServiceErrorKind.Conflict, $"A shipment with tracking number {request.TrackingNumber} already exists.");
        }

        var now = DateTimeOffset.UtcNow;
        var shipment = new ShipmentResponse
        {
            TrackingNumber = request.TrackingNumber,
            OriginBranchCode = request.OriginBranchCode,
            Recipient = Recipient(request.RecipientName, request.RecipientPhone, request.RecipientAddress, request.City),
            WeightKg = request.WeightKg,
            Status = ShipmentStatus.Created,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        _shipments.Add(shipment);
        return shipment;
    });

    public Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request) => AnswerAsync(() =>
    {
        RequireAdmin();
        RequireWeight(request.WeightKg);
        var shipment = Find(trackingNumber);

        // A new object, as the API gives. A page that still holds the old one would otherwise not see a change.
        var updated = new ShipmentResponse
        {
            TrackingNumber = shipment.TrackingNumber,
            OriginBranchCode = shipment.OriginBranchCode,
            Recipient = Recipient(request.RecipientName, request.RecipientPhone, request.RecipientAddress, request.City),
            WeightKg = request.WeightKg,
            Status = shipment.Status,
            LatestScan = shipment.LatestScan,
            CreatedAtUtc = shipment.CreatedAtUtc,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
        };
        _shipments[_shipments.IndexOf(shipment)] = updated;
        return updated;
    });

    /// <summary>Only couriers change a status in the API, and couriers do not use this app.</summary>
    public Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status) =>
        AnswerAsync<ShipmentResponse>(() => throw Forbidden());

    public Task DeleteShipmentAsync(string trackingNumber) => AnswerAsync(() =>
    {
        RequireAdmin();
        var shipment = Find(trackingNumber);
        return shipment.Status == ShipmentStatus.Created
            ? _shipments.Remove(shipment)
            : throw new DataServiceException(ServiceErrorKind.Conflict, $"Shipment {trackingNumber} is {shipment.Status}. Only shipments in Created status can be deleted.");
    });

    /// <summary>Answers after a short wait, as a server would, so the loading states can be seen.</summary>
    private static async Task<T> AnswerAsync<T>(Func<T> answer)
    {
        await Task.Delay(400);
        return answer();
    }

    private static DataServiceException Forbidden() => new(ServiceErrorKind.Forbidden, "You don't have permission to do this.");

    private static RecipientResponse Recipient(string name, string phone, string address, string city) =>
        new() { Name = name, Phone = phone, Address = address, City = city };

    private void RequireAdmin()
    {
        if (Session?.Role != "Admin")
        {
            throw Forbidden();
        }
    }

    private static void RequireWeight(double weightKg)
    {
        if (weightKg is < 0.1 or > 70)
        {
            throw new DataServiceException(
                ServiceErrorKind.Validation,
                "The server did not accept some of the details.",
                new Dictionary<string, string> { ["weightKg"] = "The field WeightKg must be between 0.1 and 70." });
        }
    }

    private int Count(ShipmentStatus status) => _shipments.Count(shipment => shipment.Status == status);

    private IEnumerable<ShipmentResponse> NewestFirst() => _shipments.OrderByDescending(shipment => shipment.CreatedAtUtc);

    private ShipmentResponse Find(string trackingNumber) =>
        _shipments.Find(shipment => shipment.TrackingNumber == trackingNumber)
        ?? throw new DataServiceException(ServiceErrorKind.NotFound, "Shipment not found. It may have been deleted.");

    private void Add(int index, ShipmentStatus status)
    {
        var created = DateTimeOffset.UtcNow.AddHours(-3 * index);
        var trackingNumber = string.Create(CultureInfo.InvariantCulture, $"APX-{20000001 + index}");
        var city = Cities[index % Cities.Length];
        ScanType[] steps = status switch
        {
            ShipmentStatus.Created => [],
            ShipmentStatus.PickedUp => [ScanType.Pickup],
            ShipmentStatus.Delivered => [ScanType.Pickup, ScanType.InTransit, ScanType.Delivered],
            ShipmentStatus.Failed => [ScanType.Pickup, ScanType.InTransit, ScanType.Failed],
            _ => [ScanType.Pickup, ScanType.InTransit],
        };
        _scans[trackingNumber] = [.. steps.Select((type, step) => new ScanResponse
        {
            ScanId = $"sample-{index}-{step}",
            ScanType = type,
            CourierId = "C-100",
            Location = step == 0 ? $"Branch {Branches[index % Branches.Length]}" : $"{city} depot",
            ScannedAtUtc = created.AddMinutes(40 * (step + 1)),
            ReceivedAtUtc = created.AddMinutes((40 * (step + 1)) + 2),
            Notes = type == ScanType.Failed ? "Nobody at home" : null,
            RecipientSignatureName = type == ScanType.Delivered ? $"Sample Recipient {index + 1}" : null,
        })];
        var latest = _scans[trackingNumber].LastOrDefault();
        _shipments.Add(new ShipmentResponse
        {
            TrackingNumber = trackingNumber,
            OriginBranchCode = Branches[index % Branches.Length],
            Recipient = Recipient($"Sample Recipient {index + 1}", $"+61 2 5550 {1000 + index}", $"{index + 1} Example Street", city),
            WeightKg = 0.5 + (index % 12),
            Status = status,
            LatestScan = latest is null ? null : new LatestScanResponse { ScanType = latest.ScanType, Location = latest.Location, ScannedAtUtc = latest.ScannedAtUtc },
            CreatedAtUtc = created,
            UpdatedAtUtc = latest?.ScannedAtUtc ?? created,
        });
    }
}
