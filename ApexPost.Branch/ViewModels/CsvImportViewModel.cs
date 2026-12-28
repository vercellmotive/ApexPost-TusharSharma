using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// UC5: a customer's CSV file into shipments. First a preview of the valid and invalid rows, then the valid ones go to the
/// API one after the other, and every answer is shown at its row.
/// </summary>
public sealed partial class CsvImportViewModel(IShipmentDataService data, AppSettings settings) : ViewModelBase
{
    private const long LargestFile = 1024 * 1024;

    /// <summary>
    /// Android goes by the type of the file and Windows by its extension. Some Android apps call a CSV plain text, and those that
    /// know it from Excel call it an Excel file. The name is checked after the choice, so a real .xls is still refused.
    /// </summary>
    private static readonly PickOptions CsvFiles = new()
    {
        PickerTitle = "Shipments (.csv)",
        FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.Android] = ["text/csv", "text/comma-separated-values", "application/csv", "application/vnd.ms-excel", "text/plain"],
            [DevicePlatform.WinUI] = [".csv"],
        }),
    };

    [ObservableProperty]
    public partial string? FileName { get; private set; }

    public ObservableCollection<CsvRowGroup> Groups { get; } = [];

    /// <summary>The rows of this import that the API has answered, whatever the answer was. The bar shows them.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress))]
    public partial int Sent { get; private set; }

    /// <summary>The rows of this import that became a shipment, for "7 of 12 imported".</summary>
    [ObservableProperty]
    public partial int Imported { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress))]
    public partial int Total { get; private set; }

    [ObservableProperty]
    public partial bool IsImporting { get; private set; }

    /// <summary>Bound two-way to the switch, and remembered for the next file.</summary>
    [ObservableProperty]
    public partial bool StopAtFirstError { get; set; } = settings.StopImportAtFirstError;

    /// <summary>What became of the file, once an import has ended.</summary>
    [ObservableProperty]
    public partial string? Result { get; private set; }

    public double Progress => Total == 0 ? 0 : (double)Sent / Total;

    private IEnumerable<CsvRow> Rows => Groups.SelectMany(group => group);

    protected override IEnumerable<IRelayCommand> BusyCommands => [PickCommand, ImportCommand];

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task PickAsync() => RunAsync(async () =>
    {
        if (await FilePicker.Default.PickAsync(CsvFiles) is not { } file)
        {
            return;
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new DeviceFeatureException($"{file.FileName} is not a .csv file.");
        }

        await using var stream = await file.OpenReadAsync();
        if (stream.CanSeek && stream.Length > LargestFile)
        {
            throw new DeviceFeatureException("The file is larger than 1 MB. Split it into smaller files.");
        }

        using var reader = new StreamReader(stream);
        try
        {
            Show(file.FileName, CsvShipmentReader.Read(await reader.ReadToEndAsync(), AppSettings.ImportMaximumRows));
        }
        catch (FormatException exception)
        {
            throw new DeviceFeatureException(exception.Message, innerException: exception);
        }
    });

    private bool CanImport() => IsIdle && Rows.Any(row => row.CanBeSent);

    partial void OnStopAtFirstErrorChanged(bool value) => settings.StopImportAtFirstError = value;

    /// <summary>
    /// Sends the rows that can be sent. Cancel also breaks off the call that is on its way, so nobody waits for a slow server.
    /// That row then says that no answer came. What an error does to the other rows is the choice of the switch.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanImport), IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private Task ImportAsync(CancellationToken cancellationToken) => RunAsync(async () =>
    {
        var rows = Rows.ToList();
        (Sent, Imported, Total, Result, IsImporting) = (0, 0, rows.Count(row => row.CanBeSent), null, true);
        ImportResult? end = null;
        try
        {
            end = await ShipmentImporter.RunAsync(rows, StopAtFirstError, data.CreateShipmentAsync, CountAnswer, cancellationToken);
        }
        finally
        {
            IsImporting = false;
            Result = Summary(end);
        }
    });

    private void CountAnswer(CsvRow row)
    {
        Sent++;
        Imported += row.State == CsvRowState.Imported ? 1 : 0;
    }

    private void Show(string name, IReadOnlyList<CsvRow> rows)
    {
        FileName = name;
        (Sent, Imported, Total, Result) = (0, 0, 0, null);
        var valid = rows.Where(row => row.State == CsvRowState.Ready).ToList();
        var invalid = rows.Where(row => row.State == CsvRowState.Invalid).ToList();
        Groups.Clear();
        if (valid.Count > 0)
        {
            Groups.Add(new CsvRowGroup($"Valid ({valid.Count})", valid));
        }

        if (invalid.Count > 0)
        {
            Groups.Add(new CsvRowGroup($"Not valid ({invalid.Count}), not sent", invalid));
        }
    }

    /// <param name="end">Null when the server was gone. The message above the list then says so.</param>
    private string Summary(ImportResult? end)
    {
        int Count(CsvRowState state) => Rows.Count(row => row.State == state);

        var parts = new List<string> { $"{Count(CsvRowState.Imported)} imported" };
        void Add(CsvRowState state, string words)
        {
            if (Count(state) is > 0 and var count)
            {
                parts.Add($"{count} {words}");
            }
        }

        Add(CsvRowState.Duplicate, "already existed");
        Add(CsvRowState.Refused, "refused");
        Add(CsvRowState.NoAnswer, "without an answer");
        Add(CsvRowState.NotSent, "not sent");
        Add(CsvRowState.Invalid, "not valid");
        var ending = end?.Ending switch
        {
            ImportEnding.Cancelled => "Cancelled: ",
            ImportEnding.Stopped => $"Stopped at line {end.Line}: ",
            _ => string.Empty,
        };
        return ending + string.Join(", ", parts);
    }
}
