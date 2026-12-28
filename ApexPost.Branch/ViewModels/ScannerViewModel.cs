using System.Diagnostics;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// The one scanner page, for three purposes: <c>scanner?purpose=find</c> opens the shipment or offers to create it,
/// <c>scanner?purpose=intake</c> hands the number back, and <c>scanner?purpose=bag</c> fills the bag it was given. A typed
/// number takes the same path as a scanned one, so the page is useful without a camera too.
/// </summary>
public sealed partial class ScannerViewModel(IShipmentDataService data, PermissionService permissions, ScanFeedback feedback, LabelPictureReader pictures)
    : ViewModelBase, IQueryAttributable
{
    /// <summary>A label that stays in view is read many times a second. It counts again once it was out of view this long.</summary>
    private static readonly TimeSpan OutOfView = TimeSpan.FromSeconds(3);

    private readonly Stopwatch _searching = new();
    private string? _lastValue;
    private DateTime _lastSeen;
    private bool _isOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBag), nameof(Title), nameof(Hint))]
    public partial ScanPurpose Purpose { get; private set; }

    /// <summary>In bag mode: the bag of the page below, which gets the same object back.</summary>
    [ObservableProperty]
    public partial DispatchBag? Bag { get; private set; }

    /// <summary>True once the camera may be used. The camera view is made then, and not before the permission is given.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleTorchCommand))]
    public partial bool HasCamera { get; private set; }

    /// <summary>True while the camera looks for a code. It rests while a result is on screen.</summary>
    [ObservableProperty]
    public partial bool IsScanning { get; private set; }

    [ObservableProperty]
    public partial bool IsTorchOn { get; private set; }

    /// <summary>Bound two-way to the field for typing a number.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseTypedCommand))]
    public partial string? TypedNumber { get; set; }

    /// <summary>What was read last, as it was read, also when it is no tracking number.</summary>
    [ObservableProperty]
    public partial string? ScannedValue { get; private set; }

    /// <summary>What the page is doing, or what became of the last scan.</summary>
    [ObservableProperty]
    public partial string? Status { get; private set; }

    /// <summary>How long the camera looked before it read the code, for example "Read in 0.84 s (QrCode)".</summary>
    [ObservableProperty]
    public partial string? ReadTime { get; private set; }

    /// <summary>True when the scan found no shipment with a proper number, so one can be created with it.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateShipmentCommand))]
    public partial bool CanCreate { get; private set; }

    [ObservableProperty]
    public partial ScanSignal Signal { get; private set; }

    public bool IsBag => Purpose == ScanPurpose.Bag;

    public string Title => Purpose switch
    {
        ScanPurpose.Intake => "Scan the parcel",
        ScanPurpose.Bag => "Scan into the bag",
        _ => "Scan to find",
    };

    public string Hint => LabelPictureReader.HasLiveScanner ? "Hold the QR code or barcode inside the frame" : "No scanner on this device: type the number, or open a picture of the label";

    /// <summary>True where the camera cannot scan. A picture of a label can then be read from a file.</summary>
    public bool CanReadPicture { get; } = !LabelPictureReader.HasLiveScanner;

    protected override IEnumerable<IRelayCommand> BusyCommands => [UseTypedCommand, CreateShipmentCommand, ReadPictureCommand];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (Enum.TryParse<ScanPurpose>(Routes.Text(query, Routes.Purpose), ignoreCase: true, out var purpose))
        {
            Purpose = purpose;
        }

        if (query.TryGetValue(Routes.Bag, out var bag))
        {
            Bag = (DispatchBag)bag;
        }

        Status ??= Hint;
    }

    [RelayCommand]
    private Task AppearingAsync()
    {
        _isOpen = true;
        return LabelPictureReader.HasLiveScanner && !HasCamera ? RunAsync(StartCameraAsync) : Task.CompletedTask;
    }

    /// <summary>The camera and the lamp must not stay on behind another page.</summary>
    [RelayCommand]
    private void Disappearing()
    {
        _isOpen = false;
        IsTorchOn = false;
        IsScanning = false;
    }

    /// <summary>From the camera, many times a second while a code is in view.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ScannedAsync(ScannedCode code)
    {
        if (!IsScanning || IsBusy)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var stillInView = code.Value == _lastValue && now - _lastSeen < OutOfView;
        (_lastValue, _lastSeen) = (code.Value, now);
        if (stillInView)
        {
            return;
        }

        ReadTime = $"Read in {_searching.Elapsed.TotalSeconds:F2} s ({code.Format})";
        await UseAsync(code.Value.Trim());
        _lastSeen = DateTime.UtcNow;
        _searching.Restart();
    }

    private bool CanUseTyped() => IsIdle && ShipmentRules.IsTrackingNumber(TypedNumber);

    [RelayCommand(CanExecute = nameof(CanUseTyped))]
    private async Task UseTypedAsync()
    {
        ReadTime = null;
        var number = TypedNumber!;
        TypedNumber = null;
        await UseAsync(number);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task ReadPictureAsync()
    {
        ScannedCode? code = null;
        await RunAsync(async () => code = await pictures.PickAsync());
        if (code is not null)
        {
            ReadTime = $"Read from a picture ({code.Format})";
            await UseAsync(code.Value.Trim());
        }
    }

    [RelayCommand(CanExecute = nameof(HasCamera))]
    private void ToggleTorch() => IsTorchOn = !IsTorchOn;

    [RelayCommand]
    private void ScanAgain()
    {
        ScannedValue = null;
        ReadTime = null;
        CanCreate = false;
        Status = Hint;
        ShowMessage(null);
        _lastValue = null;
        _searching.Restart();
        IsScanning = HasCamera;
    }

    private bool CanCreateShipment() => IsIdle && CanCreate;

    /// <summary>
    /// Two steps, because New shipment is a page of the flyout: first this page is closed, or it would still be on top of the
    /// page below when the person comes back there.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCreateShipment))]
    private Task CreateShipmentAsync() => GuardAsync(async () =>
    {
        await Routes.GoToAsync("..");
        await Routes.GoToAsync(Routes.For($"//{Routes.NewShipment}", Routes.TrackingNumber, ScannedValue!));
    });

    /// <summary>Back to the bag page, with the bag.</summary>
    [RelayCommand]
    private Task DoneAsync() => GuardAsync(() => Bag is null ? Routes.GoToAsync("..") : Routes.GoToAsync("..", (Routes.Bag, Bag)));

    private async Task StartCameraAsync()
    {
        try
        {
            await permissions.RequireCameraAsync();
        }
        catch (DeviceFeatureException)
        {
            Status = "The camera is off. Type the number below.";
            throw;
        }

        HasCamera = true;
        if (_isOpen)
        {
            ScanAgain();
        }
    }

    private Task UseAsync(string value) => Purpose switch
    {
        ScanPurpose.Bag => AddToBagAsync(value),
        ScanPurpose.Intake => ReturnAsync(value),
        _ => FindAsync(value),
    };

    /// <summary>UC1: open the shipment in place of this page, or offer to create it.</summary>
    private async Task FindAsync(string value)
    {
        IsScanning = false;
        ScannedValue = value;
        CanCreate = false;
        if (!ShipmentRules.IsTrackingNumber(value))
        {
            Status = "This is not an ApexPost tracking number";
            await SignalAsync(ScanSignal.Rejected);
            return;
        }

        Status = "Looking for the shipment…";
        var found = false;
        var asked = await RunAsync(async () => found = await data.FindShipmentAsync(value) is not null);
        if (!asked)
        {
            Status = "The shipment could not be looked up";
        }
        else if (found)
        {
            Status = "Found";
            await SignalAsync(ScanSignal.Accepted);
            await GuardAsync(() => Routes.GoToAsync(Routes.For($"../{Routes.ShipmentDetails}", Routes.TrackingNumber, value)));
        }
        else
        {
            Status = "No shipment has this number";
            CanCreate = true;
            await SignalAsync(ScanSignal.Rejected);
        }
    }

    /// <summary>UC2: hand the number back to the page that asked for it.</summary>
    private async Task ReturnAsync(string value)
    {
        ScannedValue = value;
        if (!ShipmentRules.IsTrackingNumber(value))
        {
            Status = "This is not an ApexPost tracking number. Keep scanning.";
            await SignalAsync(ScanSignal.Rejected);
            return;
        }

        IsScanning = false;
        Status = "Label read";
        await SignalAsync(ScanSignal.Accepted);
        await GuardAsync(() => Routes.GoToAsync("..", (Routes.Scanned, value)));
    }

    /// <summary>UC3: into the bag, unless it is full, holds the parcel already, or the API does not know the number.</summary>
    private async Task AddToBagAsync(string value)
    {
        if (Bag is not { } bag)
        {
            return;
        }

        ScannedValue = value;
        if (!ShipmentRules.IsTrackingNumber(value))
        {
            await RefuseAsync("This is not an ApexPost tracking number");
        }
        else if (bag.Contains(value))
        {
            bag.RejectDuplicate(value);
            await RefuseAsync("Already in this bag");
        }
        else if (bag.Fill.IsFull)
        {
            await RefuseAsync($"The bag is full ({bag.Limit}). Close it and start another.");
        }
        else
        {
            Status = "Checking…";
            Client.ShipmentResponse? shipment = null;
            if (!await RunAsync(async () => shipment = await data.FindShipmentAsync(value)))
            {
                Status = "Not added: the number could not be checked";
            }
            else if (shipment is null)
            {
                bag.RejectUnknown(value);
                await RefuseAsync("No shipment has this number");
            }
            else
            {
                bag.Add(value, shipment.Recipient.City, shipment.WeightKg);
                Status = $"Added, for {shipment.Recipient.City}";
                await SignalAsync(ScanSignal.Accepted);
            }
        }
    }

    private Task RefuseAsync(string reason)
    {
        Status = reason;
        return SignalAsync(ScanSignal.Rejected);
    }

    /// <summary>The flash and the buzz. The flash is short, and scanning goes on under it.</summary>
    private async Task SignalAsync(ScanSignal signal)
    {
        Signal = signal;
        if (signal == ScanSignal.Accepted)
        {
            feedback.Accepted();
            await Task.Delay(450);
        }
        else
        {
            await feedback.RejectedAsync();
            await Task.Delay(250);
        }

        Signal = ScanSignal.None;
    }
}
