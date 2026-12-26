using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC4: the label on its own page, <c>label?trackingNumber=APX-12345678</c>, large enough to scan or to print.</summary>
public sealed partial class LabelViewModel(IShipmentDataService data, IFileSaver files) : ViewModelBase, IQueryAttributable
{
    private string? _trackingNumber;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SavePictureCommand))]
    public partial ShipmentResponse? Shipment { get; private set; }

    [ObservableProperty]
    public partial string? SaveResult { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [SavePictureCommand];

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _trackingNumber = Routes.Text(query, Routes.TrackingNumber) ?? _trackingNumber;

    [RelayCommand]
    private Task AppearingAsync() => Shipment is null
        ? LoadOnAppearingAsync(async () => Shipment = await data.GetShipmentAsync(_trackingNumber!))
        : Task.CompletedTask;

    private bool HasShipment() => IsIdle && Shipment is not null;

    /// <summary>A PNG of the label, to print from any program. The page passes the label, which can draw itself.</summary>
    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task SavePictureAsync(IPictureSource label) => RunAsync(async () =>
    {
        SaveResult = null;
        await using var stream = await label.DrawAsync() ?? throw new DeviceFeatureException("The label could not be drawn. Try again.", canRetry: true);
        var result = await files.SaveAsync($"{Shipment!.TrackingNumber}.png", stream, CancellationToken.None);
        SaveResult = result.IsSuccessful ? $"Saved to {result.FilePath}" : "The picture was not saved";
    });
}
