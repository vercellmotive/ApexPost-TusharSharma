using System.Globalization;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// The edit page. The API has one endpoint for the details and another for the status, so Save calls the ones that are
/// needed. Every button stays available whatever the role or status: the API decides, and its answer is shown.
/// </summary>
public sealed class EditShipmentViewModel : ShipmentFormViewModel
{
    private ShipmentResponse _shipment;

    public EditShipmentViewModel(IShipmentDataService data, ShipmentResponse shipment)
        : base(data)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        _shipment = shipment;
        TrackingNumber.Value = shipment.TrackingNumber;
        Branches.Add(shipment.OriginBranchCode);
        OriginBranch.Value = shipment.OriginBranchCode;
        RecipientName.Value = shipment.Recipient.Name;
        RecipientPhone.Value = shipment.Recipient.Phone;
        RecipientAddress.Value = shipment.Recipient.Address;
        City.Value = shipment.Recipient.City;
        WeightKg.Value = shipment.WeightKg.ToString(CultureInfo.CurrentCulture);
        SelectedStatus = StatusNames.For(shipment.Status);
        DeleteCommand = BusyCommand(DeleteAsync);
    }

    public override bool IsNew => false;

    public IReadOnlyList<string> Statuses { get; } = Enum.GetValues<ShipmentStatus>().Select(StatusNames.For).ToList();

    public string SelectedStatus
    {
        get;
        set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand DeleteCommand { get; }

    protected override async Task SaveAsync()
    {
        if (ReadWeight() is not { } weight)
        {
            return;
        }

        var status = Enum.GetValues<ShipmentStatus>().First(value => StatusNames.For(value) == SelectedStatus);
        var statusChanged = status != _shipment.Status;
        var saveDetails = !statusChanged || DetailsChanged(weight);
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

        await Shell.Current.Navigation.PopAsync();
    }

    protected override Task CancelAsync() => Shell.Current.Navigation.PopAsync();

    private bool DetailsChanged(double weight) =>
        RecipientName.Text != _shipment.Recipient.Name
        || RecipientPhone.Text != _shipment.Recipient.Phone
        || RecipientAddress.Text != _shipment.Recipient.Address
        || City.Text != _shipment.Recipient.City
        || Math.Abs(weight - _shipment.WeightKg) > 0.0005;

    private async Task DeleteAsync()
    {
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

                // The details page below is about a shipment that is gone, so go straight back to the list.
                await Shell.Current.Navigation.PopToRootAsync();
            });
        }
    }
}
