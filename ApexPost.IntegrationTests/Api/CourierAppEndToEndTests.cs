using ApexPost.Api.Security;
using ApexPost.Courier.Core.Api;
using ApexPost.Courier.Core.Auth;
using ApexPost.Courier.Core.Resilience;
using ApexPost.Courier.Core.Sync;
using ApexPost.Courier.Offline.Storage;
using ApexPost.Tracking.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OfflineScanType = ApexPost.Courier.Offline.Domain.ScanType;
using OfflineSyncStatus = ApexPost.Courier.Offline.Domain.SyncStatus;
using OfflineScan = ApexPost.Courier.Offline.Domain.ShipmentScan;
using ApexPost.Testing.Tracking;
using ApexPost.Testing.Api;

namespace ApexPost.IntegrationTests.Api;

/// <summary>
/// The Part D flow end to end, with no fakes between the app logic and the API: the courier app's sync service,
/// typed client, auth handler, resilience pipeline and Couchbase Lite store, talking to the real API pipeline.
/// </summary>
public sealed class CourierAppEndToEndTests : IDisposable
{
    private readonly ApiFactory _api = new("Development");
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "apexpost-e2e", Guid.NewGuid().ToString("N"));
    private readonly CourierDatabase _database;
    private readonly CouchbaseScanRepository _scans;
    private readonly ServiceProvider _app;
    private readonly Connectivity _connectivity = new();
    private readonly ScanSyncService _sync;
    private readonly TokenStore _tokens = new();

    public CourierAppEndToEndTests()
    {
        _api.Store.Seed(Make.Shipment("APX-10000001"));
        _database = new CourierDatabase(new CourierDatabaseOptions { Directory = _folder, FieldProtector = new AesGcmFieldProtector(AesGcmFieldProtector.NewKey()) });
        _scans = new CouchbaseScanRepository(_database);

        // The same registration as MauiProgram, with the in-memory API server as the network.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ITokenStore>(_tokens);
        services.AddSingleton<SessionEvents>();
        services.AddTransient<AuthHeaderHandler>();
        services.AddHttpClient<ApexApiClient>(client => client.BaseAddress = _api.Server.BaseAddress)
            .AddHttpMessageHandler<AuthHeaderHandler>()
            .AddApexResilience(new ApexResilienceOptions { RetryBaseDelay = TimeSpan.FromMilliseconds(1) })
            .ConfigurePrimaryHttpMessageHandler(() => _api.Server.CreateHandler());
        _app = services.BuildServiceProvider();
        _sync = new ScanSyncService(_scans, () => new ApiShipmentUploader(Client), _connectivity, _api.Clock, NullLogger<ScanSyncService>.Instance);
    }

    private Task SignInAsync(string courierId) => _tokens.SetAsync(ApiFactory.Token([ApexPostRoles.Courier], courierId));

    private ApexApiClient Client => _app.GetRequiredService<ApexApiClient>();

    public void Dispose()
    {
        _sync.Dispose();
        _app.Dispose();
        _database.Dispose();
        _api.Dispose();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task Reconnect_ScansSavedOffline_UploadOnceAndBecomeSynced()
    {
        // Arrange
        // Signed in as courier CR-1001, then airplane mode: 25 scans are saved on the device as Pending, as the New
        // Scan screen does, and nothing reaches the server.
        await SignInAsync(Make.CourierId);
        _connectivity.Set(false);
        for (var index = 0; index < 25; index++)
        {
            _api.Clock.Advance(TimeSpan.FromMinutes(1));
            var delivered = index == 24;
            _scans.Create(OfflineScan.CreatePending(
                "APX-10000001",
                delivered ? OfflineScanType.Delivered : OfflineScanType.InTransit,
                CourierIdentity.CourierIdFrom(_tokens.Token)!,
                $"Stop {index + 1}",
                _api.Clock.GetUtcNow(),
                recipientSignatureName: delivered ? "Mia Fictional" : null));
        }

        var pendingWhileOffline = _scans.FindPending().Count;
        var onServerWhileOffline = _api.Store.AllScans.Count;

        // Act
        // Back online: the connectivity event starts the upload by itself, in batches of 20.
        _connectivity.Set(true);
        await _sync.BackgroundRun!;
        var firstReport = _sync.LastReport!;
        var pendingAfterReconnect = _scans.FindPending().Count;
        var statusesAfterReconnect = _scans.GetAll().Select(scan => scan.SyncStatus).ToList();
        var onServerAfterReconnect = _api.Store.AllScans.Count;
        // Then a reply is lost on the way back: the device still thinks one scan is Pending and sends it again.
        _scans.UpdateSyncStatus(_scans.GetAll()[0].Id, OfflineSyncStatus.Pending);
        var again = await _sync.SyncPendingAsync();
        var shipment = await Client.GetShipmentAsync("APX-10000001");

        // Assert
        Assert.Equal(25, pendingWhileOffline);
        Assert.Equal(0, onServerWhileOffline);
        Assert.Equal(25, firstReport.Synced);
        Assert.Equal(0, pendingAfterReconnect);
        Assert.All(statusesAfterReconnect, status => Assert.Equal(OfflineSyncStatus.Synced, status));
        Assert.Equal(25, onServerAfterReconnect);
        Assert.Equal("Mia Fictional", _api.Store.AllScans.Single(scan => scan.ScanType == ScanType.Delivered).RecipientSignatureName);
        Assert.Equal(1, again.Synced);
        Assert.Equal(25, _api.Store.AllScans.Count);
        Assert.True(shipment.Succeeded);
        Assert.Equal(ScanKind.Delivered, shipment.Value.LatestScan?.ScanType);
    }

    [Fact]
    public async Task SyncNow_ServerRefusesScan_MarksItFailedWithReason()
    {
        // Arrange
        await SignInAsync(Make.CourierId);
        var unknown = _scans.Create(OfflineScan.CreatePending("APX-99999999", OfflineScanType.Pickup, Make.CourierId, "Depot", _api.Clock.GetUtcNow()));

        // Act
        var report = await _sync.SyncPendingAsync();

        // Assert
        Assert.Equal(OfflineSyncStatus.Failed, _scans.Get(unknown.Id)!.SyncStatus);
        Assert.Equal("No shipment has tracking number APX-99999999.", Assert.Single(report.Failures).Reason);
    }

    [Fact]
    public async Task SyncNow_TokenForAnotherCourier_MarksScanFailedAndStoresNothing()
    {
        // Arrange
        await SignInAsync("CR-2002");
        var scan = _scans.Create(OfflineScan.CreatePending("APX-10000001", OfflineScanType.Pickup, Make.CourierId, "Depot", _api.Clock.GetUtcNow()));

        // Act
        var report = await _sync.SyncPendingAsync();

        // Assert
        Assert.Equal(OfflineSyncStatus.Failed, _scans.Get(scan.Id)!.SyncStatus);
        Assert.Contains("own courier id", Assert.Single(report.Failures).Reason);
        Assert.Empty(_api.Store.AllScans);
    }

    private sealed class TokenStore : ITokenStore
    {
        public string? Token { get; private set; }

        public Task<string?> GetAsync() => Task.FromResult(Token);

        public Task SetAsync(string token)
        {
            Token = token;
            return Task.CompletedTask;
        }

        public Task ClearAsync()
        {
            Token = null;
            return Task.CompletedTask;
        }
    }

    private sealed class Connectivity : IConnectivityMonitor
    {
        public bool IsOnline { get; private set; } = true;

        public event EventHandler<bool>? ConnectivityChanged;

        public void Set(bool online)
        {
            IsOnline = online;
            ConnectivityChanged?.Invoke(this, online);
        }
    }
}
