using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The New shipment page. The API gives every new shipment the Created status.</summary>
public sealed class CreateShipmentViewModel : ShipmentFormViewModel
{
    public CreateShipmentViewModel(IShipmentDataService data)
        : base(data) => LoadCommand = BusyCommand(() => RunAsync(LoadBranchesAsync), () => Branches.Count == 0);

    public override bool IsNew => true;

    /// <summary>Fetches the branch codes the first time the page is shown.</summary>
    public AsyncRelayCommand LoadCommand { get; }

    protected override async Task SaveAsync()
    {
        if (ReadWeight() is not { } weight)
        {
            return;
        }

        await Data.CreateShipmentAsync(new CreateShipmentRequest
        {
            TrackingNumber = TrackingNumber.Text.ToUpperInvariant(),
            OriginBranchCode = OriginBranch.Text,
            RecipientName = RecipientName.Text,
            RecipientPhone = RecipientPhone.Text,
            RecipientAddress = RecipientAddress.Text,
            City = City.Text,
            WeightKg = weight,
        });
        await LeaveAsync();
    }

    protected override Task CancelAsync() => LeaveAsync();

    /// <summary>The API refuses a new shipment with a 409 only when its tracking number is taken, so that field is marked.</summary>
    protected override void OnFailed(DataServiceException exception)
    {
        base.OnFailed(exception);
        if (exception.Kind == ServiceErrorKind.Conflict)
        {
            TrackingNumber.Error = "Already used. Check the number on the label.";
        }
    }

    private async Task LoadBranchesAsync()
    {
        foreach (var code in await Data.GetBranchCodesAsync())
        {
            Branches.Add(code);
        }
    }

    /// <summary>Back to the list, which loads again when it appears. The flyout keeps this page, so it is emptied first.</summary>
    private Task LeaveAsync()
    {
        foreach (var field in Fields)
        {
            field.Value = null;
            field.Error = null;
        }

        ShowMessage(null);
        return Routes.GoToAsync(Routes.Shipments);
    }
}
