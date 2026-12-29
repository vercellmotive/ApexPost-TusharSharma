using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// One shipment, <c>shipment-details?trackingNumber=APX-12345678</c>: its details and scans from the API, its intake records
/// from this device, and its label. It gets only the number and loads the rest, also when the person comes back to it.
/// </summary>
public sealed partial class ShipmentDetailsViewModel(IShipmentDataService data, IntakeStore intake, IFileSaver files) : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    public partial string? TrackingNumber { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(ReceiveCommand), nameof(OpenLabelCommand))]
    public partial ShipmentResponse? Shipment { get; private set; }

    public ObservableCollection<ScanResponse> Scans { get; } = [];

    /// <summary>The times this parcel was received at this counter, newest first.</summary>
    public ObservableCollection<IntakeRecord> Intakes { get; } = [];

    /// <summary>Where the last photo was saved to.</summary>
    [ObservableProperty]
    public partial string? PhotoSaveResult { get; private set; }

    /// <summary>0 for Overview, 1 for Scan history, 2 for Intake, 3 for Label.</summary>
    [ObservableProperty]
    public partial int SelectedTab { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [EditCommand, ReceiveCommand, OpenLabelCommand, SavePhotoCommand];

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        TrackingNumber = Routes.Text(query, Routes.TrackingNumber) ?? TrackingNumber;

    [RelayCommand]
    private Task AppearingAsync() => LoadOnAppearingAsync(async () =>
    {
        // From this device first: they show even when the API does not answer.
        Fill(Intakes, await intake.ForShipmentAsync(TrackingNumber!));

        var shipment = data.GetShipmentAsync(TrackingNumber!);
        var scans = data.GetScansAsync(TrackingNumber!);
        await Task.WhenAll(shipment, scans);
        Shipment = await shipment;
        Fill(Scans, await scans);
    });

    [RelayCommand]
    private void ShowTab(string tab) => SelectedTab = int.Parse(tab, System.Globalization.CultureInfo.InvariantCulture);

    private bool HasShipment() => IsIdle && Shipment is not null;

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task EditAsync() => OpenAsync(Routes.ShipmentEdit);

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task ReceiveAsync() => OpenAsync(Routes.Intake);

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task OpenLabelAsync() => OpenAsync(Routes.Label);

    /// <summary>A copy of an intake photo where the person wants it. The app's own copy stays, and goes when its time is over.</summary>
    [RelayCommand(CanExecute = nameof(IsIdle), AllowConcurrentExecutions = false)]
    private Task SavePhotoAsync(IntakeRecord record) => RunAsync(async () =>
    {
        PhotoSaveResult = null;
        var path = Path.Combine(IntakeStore.PhotoFolder, record.PhotoFile!);
        if (!File.Exists(path))
        {
            throw new DeviceFeatureException("The photo is no longer on this device.");
        }

        await using var stream = File.OpenRead(path);
        var result = await files.SaveAsync($"{record.TrackingNumber}-{record.ReceivedAt.LocalDateTime:yyyyMMdd-HHmm}.jpg", stream, CancellationToken.None);
        PhotoSaveResult = result.IsSuccessful ? $"Saved to {result.FilePath}" : "The photo was not saved";
    });

    private Task OpenAsync(string route) => GuardAsync(() => Routes.GoToAsync(Routes.For(route, Routes.TrackingNumber, TrackingNumber!)));

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
