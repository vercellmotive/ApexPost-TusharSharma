using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// The New shipment page. The API gives every new shipment the Created status. A scan that found no shipment opens it with
/// <c>//newshipment?trackingNumber=APX-12345678</c>, and the number is then filled in.
/// </summary>
public sealed partial class CreateShipmentViewModel(IShipmentDataService data) : ShipmentFormViewModel(data), IQueryAttributable
{
    /// <summary>True once the API has given codes. The number in the picker does not tell: a typed code is added there too.</summary>
    private bool _branchesLoaded;

    public override bool IsNew => true;

    /// <summary>The query is emptied afterwards, so the number does not come back when the page is opened from the flyout.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (Routes.Text(query, Routes.TrackingNumber) is { } trackingNumber)
        {
            TrackingNumber.Value = trackingNumber;
            query.Clear();
        }
    }

    protected override async Task SaveShipmentAsync()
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

    /// <summary>The API refuses a new shipment with a 409 only when its tracking number is taken, so that field is marked.</summary>
    protected override void OnFailed(DataServiceException exception)
    {
        base.OnFailed(exception);
        if (exception.Kind == ServiceErrorKind.Conflict)
        {
            TrackingNumber.Error = "Already used. Check the number on the label.";
        }
    }

    /// <summary>Back to the list, which loads again when it appears. The flyout keeps this page, so it is emptied first.</summary>
    protected override Task LeaveAsync()
    {
        foreach (var field in Fields)
        {
            field.Value = null;
            field.Error = null;
        }

        SelectedBranch = null;

        ShowMessage(null);
        return Routes.GoToAsync($"//{Routes.Shipments}");
    }

    /// <summary>Fetches the branch codes when the page is shown, until the API has given some.</summary>
    [RelayCommand]
    private Task AppearingAsync() => _branchesLoaded ? Task.CompletedTask : LoadOnAppearingAsync(LoadBranchesAsync);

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
}
