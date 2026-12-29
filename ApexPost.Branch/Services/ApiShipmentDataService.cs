using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// The live data service: every call goes over HTTP to ApexPost.Api, version 2, through the typed client in ApexPost.Client.
/// The routes are POST api/v2/auth/token (AuthController), GET, POST, PUT, PATCH and DELETE under api/v2/shipments
/// (ShipmentsController), and GET api/v2/shipments/{trackingNumber}/scans (ShipmentScansController).
/// </summary>
public sealed class ApiShipmentDataService : IShipmentDataService
{
    /// <summary>The largest page the API returns.</summary>
    private const int LargestPage = 50;

    private readonly BearerTokenHandler _token = new();
    private readonly ApexPostClient _client;

    public ApiShipmentDataService(Uri baseAddress)
    {
        ArgumentNullException.ThrowIfNull(baseAddress);
        Source = $"Live API at {baseAddress.GetLeftPart(UriPartial.Authority)}";

        // One HttpClient for the life of the app. The first request after the API has started can take 15 seconds on a slow
        // computer, so only 30 seconds without an answer count as unreachable.
        _client = new ApexPostClient(new HttpClient(_token) { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(30) });
    }

    public string Source { get; }

    public StaffSession? Session { get; private set; }

    public bool HasExpired { get; private set; }

    public event Action? SessionStarted;

    public event Action? SessionEnded;

    public async Task SignInAsync(string email, string password)
    {
        _token.Token = null;
        Session = null;
        var answer = await CallAsync(() => _client.SignInAsync(new SignInRequest { Email = email, Password = password }), signingIn: true);
        _token.Token = answer.AccessToken;
        Session = new StaffSession(answer.DisplayName, email, string.Join(", ", answer.Roles), answer.ExpiresAtUtc);
        HasExpired = false;
        SessionStarted?.Invoke();
    }

    public void SignOut() => EndSession(expired: false);

    public Task<DashboardSummary> GetDashboardAsync() => CallAsync(async () =>
    {
        // The API has no summary endpoint. A page of one shipment per status is enough: its totalCount is the number.
        var counts = await Task.WhenAll(Enum.GetValues<ShipmentStatus>().Select(CountAsync));
        var latest = await _client.ListShipmentsAsync(1, LargestPage);
        return new DashboardSummary(
            await CountCreatedTodayAsync(latest),
            counts[(int)ShipmentStatus.Created],
            counts[(int)ShipmentStatus.InTransit],
            counts[(int)ShipmentStatus.OutForDelivery],
            counts[(int)ShipmentStatus.Delivered],
            counts[(int)ShipmentStatus.Failed],
            latest.Items.Take(5).ToList());
    });

    public Task<PagedResponseOfShipmentResponse> GetShipmentsAsync(ShipmentQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        return CallAsync(() => search is not null && search.StartsWith("APX", StringComparison.OrdinalIgnoreCase)
            ? FindByTrackingNumberAsync(search.ToUpperInvariant(), query)
            : _client.ListShipmentsAsync(query.Page, query.PageSize, query.Status, search));
    }

    public Task<ShipmentResponse> GetShipmentAsync(string trackingNumber) =>
        CallAsync(() => _client.GetShipmentAsync(trackingNumber));

    public Task<ShipmentResponse?> FindShipmentAsync(string trackingNumber) =>
        CallAsync(() => _client.FindShipmentAsync(trackingNumber));

    public Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber) =>
        CallAsync<IReadOnlyList<ScanResponse>>(async () => (await _client.ListScansAsync(trackingNumber)).ToList());

    public Task<IReadOnlyList<string>> GetBranchCodesAsync() => CallAsync<IReadOnlyList<string>>(async () =>
    {
        // v2 has no branch endpoint, so the codes offered are those on the latest shipments. Any other code can be typed
        // (MAUI-DESIGN.md, section 9).
        var latest = await _client.ListShipmentsAsync(1, LargestPage);
        return latest.Items.Select(shipment => shipment.OriginBranchCode).Distinct().Order(StringComparer.Ordinal).ToList();
    });

    public Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default) =>
        CallAsync(() => _client.CreateShipmentAsync(request, cancellationToken), cancellationToken: cancellationToken);

    public Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request) =>
        CallAsync(() => _client.UpdateShipmentAsync(trackingNumber, request));

    public Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status) =>
        CallAsync(() => _client.UpdateShipmentStatusAsync(trackingNumber, new UpdateStatusRequest { Status = status }));

    public Task DeleteShipmentAsync(string trackingNumber) => CallAsync(async () =>
    {
        await _client.DeleteShipmentAsync(trackingNumber);
        return true;
    });

    private async Task<int> CountAsync(ShipmentStatus status) =>
        (await _client.ListShipmentsAsync(1, 1, status)).TotalCount;

    /// <summary>The list is newest first, so counting stops at the first shipment made before today.</summary>
    private async Task<int> CountCreatedTodayAsync(PagedResponseOfShipmentResponse page)
    {
        var today = DateTime.Today;
        var count = 0;
        while (true)
        {
            var fromToday = page.Items.Count(shipment => shipment.CreatedAtUtc.LocalDateTime >= today);
            count += fromToday;
            if (fromToday < page.Items.Count || page.Page >= page.TotalPages)
            {
                return count;
            }

            page = await _client.ListShipmentsAsync(page.Page + 1, page.PageSize);
        }
    }

    /// <summary>The list endpoint filters by status and city only, so a tracking number is looked up directly.</summary>
    private async Task<PagedResponseOfShipmentResponse> FindByTrackingNumberAsync(string trackingNumber, ShipmentQuery query)
    {
        var shipment = await _client.FindShipmentAsync(trackingNumber);
        ShipmentResponse[] items = shipment is null || (query.Status is { } status && shipment.Status != status) ? [] : [shipment];
        return new PagedResponseOfShipmentResponse { Items = items, Page = 1, PageSize = query.PageSize, TotalCount = items.Length, TotalPages = items.Length };
    }

    /// <summary>
    /// The one way out to the API: it maps every failure, and ends the session on a 401. Only a call that the person cancelled
    /// is no failure. Without that check it would look like a timeout, and on Android like a broken connection.
    /// </summary>
    private async Task<T> CallAsync<T>(Func<Task<T>> call, bool signingIn = false, CancellationToken cancellationToken = default)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested && exception is not ApexPostApiException)
        {
            throw new OperationCanceledException("The call was cancelled.", exception, cancellationToken);
        }
        catch (Exception exception)
        {
            var error = ApiErrorMapper.Map(exception, signingIn);

            if (error.Kind == ServiceErrorKind.SessionExpired)
            {
                EndSession(expired: true);
            }

            throw error;
        }
    }

    /// <summary>Several calls can fail together (the dashboard sends seven). Only the first one ends the session.</summary>
    private void EndSession(bool expired)
    {
        if (Session is null)
        {
            return;
        }

        _token.Token = null;
        Session = null;
        HasExpired = expired;
        SessionEnded?.Invoke();
    }
}
