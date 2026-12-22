using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The New shipment page. The API gives every new shipment the Created status.</summary>
public sealed class CreateShipmentViewModel : ShipmentFormViewModel
{
    /// <summary>True once the API has given codes. The number in the picker does not tell: a typed code is added there too.</summary>
    private bool _branchesLoaded;

    public CreateShipmentViewModel(IShipmentDataService data)
        : base(data) => LoadCommand = BusyCommand(() => RunAsync(LoadBranchesAsync), () => !_branchesLoaded);

    public override bool IsNew => true;

    /// <summary>Fetches the branch codes when the page is shown, until the API has given some.</summary>
    public AsyncRelayCommand LoadCommand { get; }

    protected override async Task SaveAsync()
    {
        if (ReadWeight() is not { } weight)
        {
            return;
        }

        var branch = OriginBranch.Text.ToUpperInvariant();
        await Data.CreateShipmentAsync(new CreateShipmentRequest
        {
            TrackingNumber = TrackingNumber.Text.ToUpperInvariant(),
            OriginBranchCode = branch,
            RecipientName = RecipientName.Text,
            RecipientPhone = RecipientPhone.Text,
            RecipientAddress = RecipientAddress.Text,
            City = City.Text,
            WeightKg = weight,
        });

        // The API accepted a typed code, so the picker can offer it next time.
        if (!Branches.Contains(branch))
        {
            Branches.Add(branch);
        }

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
        var codes = await Data.GetBranchCodesAsync();
        foreach (var code in codes.Where(code => !Branches.Contains(code)))
        {
            Branches.Add(code);
        }

        _branchesLoaded = codes.Count > 0;

        // No shipment yet, so no code is known: open the text field at once.
        if (Branches.Count == 1)
        {
            SelectedBranch = TypeCode;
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

        SelectedBranch = null;

        ShowMessage(null);
        return Routes.GoToAsync(Routes.Shipments);
    }
}
