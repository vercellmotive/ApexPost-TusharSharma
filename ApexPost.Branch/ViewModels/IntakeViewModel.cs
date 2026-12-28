using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// Receiving a parcel at the counter, <c>intake?trackingNumber=APX-12345678</c>: a photo, its condition, notes, and where and
/// when. Without a number in the route, the label is scanned first. Everything stays on this device.
/// </summary>
public sealed partial class IntakeViewModel(IShipmentDataService data, IntakeStore store, PhotoStore photos, LocationService location)
    : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    public partial string? TrackingNumber { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial ShipmentResponse? Shipment { get; private set; }

    /// <summary>What the scan of the parcel's own label said. Null until it is scanned.</summary>
    [ObservableProperty]
    public partial string? LabelCheck { get; private set; }

    /// <summary>True when the parcel in hand is another one. It cannot be saved as this shipment until the right label is scanned.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsWrongLabel { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PhotoButton))]
    [NotifyCanExecuteChangedFor(nameof(RemovePhotoCommand))]
    public partial ParcelPhoto? Photo { get; private set; }

    /// <summary>Bound two-way to the group of condition buttons, which works with objects.</summary>
    [ObservableProperty]
    public partial object Condition { get; set; } = ParcelCondition.Good;

    /// <summary>Bound two-way to the notes field.</summary>
    [ObservableProperty]
    public partial string? Notes { get; set; }

    /// <summary>When Mark received here was pressed. Null until then.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial DateTimeOffset? ReceivedAt { get; private set; }

    /// <summary>Null when no place was found. The parcel can be saved without one.</summary>
    [ObservableProperty]
    public partial LocationFix? Fix { get; private set; }

    public string PhotoButton => (PhotoStore.UsesCamera, Photo) switch
    {
        (true, null) => "Take photo",
        (true, _) => "Retake",
        (false, null) => "Choose a photo file",
        _ => "Choose another",
    };

    /// <summary>On a computer the photo comes from a file, and the page says why.</summary>
    public string? PhotoHint { get; } = PhotoStore.UsesCamera ? null : "Taking a photo is not available on this device. Choose a photo file instead.";

    protected override IEnumerable<IRelayCommand> BusyCommands => [TakePhotoCommand, RemovePhotoCommand, MarkReceivedCommand, ScanLabelCommand, SaveCommand];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        TrackingNumber ??= Routes.Text(query, Routes.TrackingNumber);
        if (query.TryGetValue(Routes.Scanned, out var value) && value is string scanned)
        {
            TrackingNumber ??= scanned;
            IsWrongLabel = TrackingNumber != scanned;
            LabelCheck = IsWrongLabel
                ? $"This parcel's label is {scanned}, not {TrackingNumber}. Scan the right one before you save."
                : "The label on the parcel is right";
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => Shipment is null && TrackingNumber is not null
        ? LoadOnAppearingAsync(async () => Shipment = await data.GetShipmentAsync(TrackingNumber))
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task ScanLabelAsync() => GuardAsync(() => Routes.GoToAsync(Routes.For(Routes.Scanner, Routes.Purpose, "intake")));

    /// <summary>The old photo is deleted only once there is a new one, so closing the camera loses nothing.</summary>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task TakePhotoAsync() => RunAsync(async () =>
    {
        if (await photos.TakeAsync() is { } photo)
        {
            DeletePhoto();
            Photo = photo;
        }
    });

    private bool HasPhoto() => IsIdle && Photo is not null;

    [RelayCommand(CanExecute = nameof(HasPhoto))]
    private void RemovePhoto()
    {
        DeletePhoto();
        Photo = null;
    }

    /// <summary>The time counts at once. A place that cannot be found only leaves a message.</summary>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task MarkReceivedAsync() => RunAsync(async () =>
    {
        ReceivedAt = DateTimeOffset.Now;
        Fix = null;
        Fix = await location.GetAsync();
    });

    private bool CanSave() => IsIdle && Shipment is not null && ReceivedAt is not null && !IsWrongLabel;

    [RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
    private Task SaveAsync() => RunAsync(async () =>
    {
        await store.AddAsync(new IntakeRecord
        {
            TrackingNumber = Shipment!.TrackingNumber,
            ReceivedAt = ReceivedAt!.Value,
            Condition = (ParcelCondition)Condition,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            Latitude = Fix?.Latitude,
            Longitude = Fix?.Longitude,
            AccuracyMetres = Fix?.AccuracyMetres,
            PhotoFile = Photo?.FileName,
            ReceivedBy = data.Session?.DisplayName,
        });
        await Routes.GoToAsync("..");
    });

    private void DeletePhoto()
    {
        if (Photo is not null)
        {
            PhotoStore.Delete(Photo);
        }
    }
}
