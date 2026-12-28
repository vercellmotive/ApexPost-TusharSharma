using System.Globalization;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// The edit page, <c>shipment-edit?trackingNumber=APX-12345678</c>. It loads the shipment itself, so an edit starts from what
/// the API has now. The API has one endpoint for the details and another for the status, so Save calls the ones that are
/// needed. Every button stays available whatever the role or status: the API decides, and its answer is shown.
/// </summary>
public sealed partial class EditShipmentViewModel(IShipmentDataService data) : ShipmentFormViewModel(data), IQueryAttributable
{
    private string? _trackingNumber;
    private ShipmentResponse? _shipment;

    public override bool IsNew => false;

    public IReadOnlyList<string> Statuses { get; } = [.. Enum.GetValues<ShipmentStatus>().Select(StatusNames.For)];

    [ObservableProperty]
    public partial string? SelectedStatus { get; set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [.. base.BusyCommands, DeleteCommand];

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _trackingNumber = Routes.Text(query, Routes.TrackingNumber) ?? _trackingNumber;

    protected override async Task SaveShipmentAsync()
    {
        if (_shipment is null || ReadWeight() is not { } weight)
        {
            return;
        }

        var status = Enum.GetValues<ShipmentStatus>().First(value => StatusNames.For(value) == SelectedStatus);
        var statusChanged = status != _shipment.Status;
        var saveDetails = !statusChanged || DetailsChanged(_shipment, weight);
        if (saveDetails)
        {
            _shipment = await Data.UpdateShipmentAsync(_shipment.TrackingNumber, new UpdateShipmentRequest
            {
                RecipientName = RecipientName.Text,
                RecipientPhone = RecipientPhone.Text,
                RecipientAddress = RecipientAddress.Text,
                City = City.Text,
                WeightKg = weight,
            });
        }

        if (statusChanged)
        {
            try
            {
                await Data.ChangeStatusAsync(_shipment.TrackingNumber, status);
            }
            catch (DataServiceException exception) when (saveDetails && exception.Kind != ServiceErrorKind.SessionExpired)
            {
                // Two calls, and the first one worked. Say so, or the person would type the details again.
                throw new DataServiceException(exception.Kind, $"The details were saved, but the status was not changed. {exception.Message}", exception.FieldErrors, exception);
            }
        }

        await LeaveAsync();
    }

    protected override Task LeaveAsync() => Routes.GoToAsync("..");

    [RelayCommand]
    private Task AppearingAsync() => _shipment is null ? LoadOnAppearingAsync(LoadAsync) : Task.CompletedTask;

    private async Task LoadAsync()
    {
        _shipment = await Data.GetShipmentAsync(_trackingNumber!);
        TrackingNumber.Value = _shipment.TrackingNumber;
        OriginBranch.Value = _shipment.OriginBranchCode;
        RecipientName.Value = _shipment.Recipient.Name;
        RecipientPhone.Value = _shipment.Recipient.Phone;
        RecipientAddress.Value = _shipment.Recipient.Address;
        City.Value = _shipment.Recipient.City;
        WeightKg.Value = _shipment.WeightKg.ToString(CultureInfo.CurrentCulture);
        SelectedStatus = StatusNames.For(_shipment.Status);
    }

    private bool DetailsChanged(ShipmentResponse shipment, double weight) =>
        RecipientName.Text != shipment.Recipient.Name
        || RecipientPhone.Text != shipment.Recipient.Phone
        || RecipientAddress.Text != shipment.Recipient.Address
        || City.Text != shipment.Recipient.City
        || Math.Abs(weight - shipment.WeightKg) > 0.0005;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task DeleteAsync() => GuardAsync(async () =>
    {
        if (_shipment is null)
        {
            return;
        }

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Delete shipment?",
            $"{_shipment.TrackingNumber} for {_shipment.Recipient.Name} will be deleted. This cannot be undone.",
            "Delete",
            "Keep");
        if (confirmed)
        {
            await RunAsync(async () =>
            {
                await Data.DeleteShipmentAsync(_shipment.TrackingNumber);

                // The details page below is about a shipment that is gone, so go back past it.
                await Routes.GoToAsync("../..");
            });
        }
    });
}
