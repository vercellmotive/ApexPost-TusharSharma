using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>One line of the summary: a condition, and how many parcels came in with it.</summary>
public sealed record ConditionCount(ParcelCondition Condition, int Count);

/// <summary>UC7: what was received on one day, first as a summary, then as a CSV file where the person wants it.</summary>
public sealed partial class DayReportViewModel(IntakeStore store, IFileSaver files) : ViewModelBase
{
    /// <summary>Bound two-way to the date picker, which works with a date that may be missing.</summary>
    [ObservableProperty]
    public partial DateTime? Day { get; set; } = DateTime.Today;

    public DateTime Today { get; } = DateTime.Today;

    public ObservableCollection<IntakeRecord> Records { get; } = [];

    public ObservableCollection<ConditionCount> Conditions { get; } = [];

    [ObservableProperty]
    public partial int WithPhoto { get; private set; }

    [ObservableProperty]
    public partial int WithLocation { get; private set; }

    [ObservableProperty]
    public partial string? SaveResult { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [ExportCommand];

    [RelayCommand]
    private Task AppearingAsync() => LoadOnAppearingAsync(LoadAsync);

    partial void OnDayChanged(DateTime? value) => _ = LoadOnAppearingAsync(LoadAsync); // It lets no error out.

    private async Task LoadAsync()
    {
        SaveResult = null;
        var records = await store.ForDayAsync(Day ?? DateTime.Today);
        Records.Clear();
        foreach (var record in records)
        {
            Records.Add(record);
        }

        Conditions.Clear();
        foreach (var condition in Enum.GetValues<ParcelCondition>())
        {
            Conditions.Add(new ConditionCount(condition, records.Count(record => record.Condition == condition)));
        }

        WithPhoto = records.Count(record => record.PhotoFile is not null);
        WithLocation = records.Count(record => record.Place is not null);
    }

    private bool CanExport() => IsIdle && Records.Count > 0;

    [RelayCommand(CanExecute = nameof(CanExport), AllowConcurrentExecutions = false)]
    private Task ExportAsync(CancellationToken cancellationToken) => RunAsync(async () =>
    {
        SaveResult = null;
        using var stream = new MemoryStream(IntakeReport.ToCsv(Records));
        var result = await files.SaveAsync($"intake-{Day ?? DateTime.Today:yyyy-MM-dd}.csv", stream, cancellationToken);
        SaveResult = result.IsSuccessful ? $"Saved to {result.FilePath}" : "The file was not saved";
    });
}
