using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

/// <summary>Where a row of the CSV file stands. A converter gives each state its colour.</summary>
public enum CsvRowState
{
    /// <summary>Passed the app's own check, and is waiting to be sent.</summary>
    Ready,

    /// <summary>Has a mistake the app can see. It is not sent.</summary>
    Invalid,
    Sending,
    Imported,

    /// <summary>409: a shipment with this tracking number exists already.</summary>
    Duplicate,

    /// <summary>400 or 403: the API refused it.</summary>
    Refused,

    /// <summary>The import was cancelled, or stopped, before this row. It can still be sent.</summary>
    NotSent,

    /// <summary>Sent, but no answer came. The API may have created it. It can be sent again: a second one gets a 409.</summary>
    NoAnswer,
}

/// <summary>One row of the file: what it says, and what became of it.</summary>
public sealed partial class CsvRow(int line, string trackingNumber, string summary, CreateShipmentRequest? request, string? problem) : ObservableObject
{
    /// <summary>The line in the file, so the row can be found there.</summary>
    public int Line { get; } = line;

    public string TrackingNumber { get; } = trackingNumber.Length == 0 ? "(no tracking number)" : trackingNumber;

    public string Summary { get; } = summary;

    /// <summary>What is sent to the API. Null for an invalid row.</summary>
    public CreateShipmentRequest? Request { get; } = request;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial CsvRowState State { get; set; } = problem is null ? CsvRowState.Ready : CsvRowState.Invalid;

    /// <summary>Why the row is invalid, or what the API answered.</summary>
    [ObservableProperty]
    public partial string? Reason { get; set; } = problem;

    public string StateText => State switch
    {
        CsvRowState.Sending => "Sending",
        CsvRowState.Duplicate => "Already exists",
        CsvRowState.NotSent => "Not sent",
        CsvRowState.NoAnswer => "No answer",
        _ => State.ToString(),
    };

    public bool CanBeSent => State is CsvRowState.Ready or CsvRowState.NotSent or CsvRowState.NoAnswer;
}

/// <summary>A heading of the preview and the rows under it.</summary>
public sealed class CsvRowGroup(string name, IEnumerable<CsvRow> rows) : List<CsvRow>(rows)
{
    public string Name { get; } = name;
}
