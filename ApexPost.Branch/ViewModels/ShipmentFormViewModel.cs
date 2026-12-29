using System.Collections.ObjectModel;
using System.Globalization;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// What the create and edit screens share: the fields, the Save rule (required fields filled, no more) and putting the
/// API's messages next to the fields they are about. The API stays the judge of every value.
/// </summary>
public abstract partial class ShipmentFormViewModel : ViewModelBase
{
    /// <summary>The picker's first choice. It opens a text field for a branch that is not in the list.</summary>
    public const string TypeCode = "Type a code…";

    protected ShipmentFormViewModel(IShipmentDataService data)
    {
        Data = data;
        TrackingNumber = Field("trackingNumber");
        OriginBranch = Field("originBranchCode");
        RecipientName = Field("recipientName");
        RecipientPhone = Field("recipientPhone");
        RecipientAddress = Field("recipientAddress");
        City = Field("city");
        WeightKg = Field("weightKg");
    }

    public FormField TrackingNumber { get; }

    public FormField OriginBranch { get; }

    public FormField RecipientName { get; }

    public FormField RecipientPhone { get; }

    public FormField RecipientAddress { get; }

    public FormField City { get; }

    public FormField WeightKg { get; }

    /// <summary>What the branch picker offers. The choice to type a code is always there, also when no code is known.</summary>
    public ObservableCollection<string> Branches { get; } = [TypeCode];

    /// <summary>Bound two-way to the branch picker. A code from the list is the branch; TypeCode waits for a typed one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBranchTyped))]
    public partial string? SelectedBranch { get; set; }

    public bool IsBranchTyped => SelectedBranch == TypeCode;

    /// <summary>True on the create screen, where the tracking number and branch can still be chosen.</summary>
    public abstract bool IsNew { get; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [SaveCommand, CancelCommand];

    protected IShipmentDataService Data { get; }

    protected List<FormField> Fields { get; } = [];

    protected abstract Task SaveShipmentAsync();

    protected abstract Task LeaveAsync();

    protected override void OnFailed(DataServiceException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        foreach (var field in Fields)
        {
            field.Error = exception.FieldErrors.GetValueOrDefault(field.ApiName);
        }

        // A message about something that is not on the form would otherwise be lost, so it goes above it.
        var others = exception.FieldErrors.Where(error => !Fields.Exists(field => field.ApiName.Equals(error.Key, StringComparison.OrdinalIgnoreCase)));
        ShowMessage(string.Join(" ", others.Select(error => error.Value).Prepend(exception.Message)), exception.CanRetry);
    }

    /// <summary>
    /// The typed text as a number, or null with a message beside the field. The API takes a number, so text that is not
    /// one cannot be sent for it to judge. Whether the number is allowed is the API's decision.
    /// </summary>
    protected double? ReadWeight()
    {
        if ((double.TryParse(WeightKg.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var weight)
            || double.TryParse(WeightKg.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out weight)) && double.IsFinite(weight))
        {
            return weight;
        }

        WeightKg.Error = "Enter the weight as a number, such as 2.5.";
        return null;
    }

    partial void OnSelectedBranchChanged(string? value) => OriginBranch.Value = IsBranchTyped ? null : value;

    private bool CanSave() => IsIdle && Fields.TrueForAll(field => field.IsFilled);

    [RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
    private Task SaveAsync() => RunAsync(SaveShipmentAsync);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task CancelAsync() => GuardAsync(LeaveAsync);

    private FormField Field(string apiName)
    {
        var field = new FormField(apiName, RefreshCommands);
        Fields.Add(field);
        return field;
    }
}
