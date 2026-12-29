using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

/// <summary>One line of the bag page: a parcel in the bag, or a label that was refused, with the reason and how many times.</summary>
public sealed record BagLine(string TrackingNumber, string Detail, double WeightKg, DateTime ScannedAt, bool IsRejected, int Times = 1)
{
    /// <summary>Null for a parcel in the bag, and for a label that was refused once.</summary>
    public string? Repeated => IsRejected && Times > 1 ? $"Refused {Times} times" : null;
}

/// <summary>A heading of the bag page and the lines under it.</summary>
public sealed partial class BagGroup(string name, IEnumerable<BagLine> lines) : ObservableCollection<BagLine>(lines)
{
    public string Name { get; } = name;
}

/// <summary>How full the bag is. A converter turns it into the colour of the counter.</summary>
public sealed record BagFill(int Count, int Limit)
{
    public double Share => Limit == 0 ? 1 : (double)Count / Limit;

    public bool IsFull => Count >= Limit;
}

/// <summary>
/// A bag of parcels on its way out: what is in it, what was refused, when its first label was scanned and when it was closed.
/// The scanner page, the bag page and the summary page hand this one object to each other with ShellNavigationQueryParameters.
/// </summary>
public sealed partial class DispatchBag(int limit, TimeProvider? clock = null) : ObservableObject
{
    private const string Duplicate = "Already in this bag";
    private const string Unknown = "No shipment has this number";

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly List<BagLine> _rejected = [];

    public int Limit { get; private set; } = limit;

    /// <summary>The time of the first scan, whether it was accepted or refused. Null while nothing was scanned.</summary>
    public DateTime? StartedAt { get; private set; }

    public DateTime? ClosedAt { get; private set; }

    public ObservableCollection<BagLine> Items { get; } = [];

    public IReadOnlyList<BagLine> Rejected => _rejected;

    public int DuplicatesRejected => Labels(Duplicate).Count();

    public int UnknownRejected => Labels(Unknown).Count();

    /// <summary>For the summary: how many labels, and how many times they were refused.</summary>
    public string DuplicatesText => Describe(Duplicate);

    public string UnknownText => Describe(Unknown);

    public BagFill Fill => new(Items.Count, Limit);

    public double TotalWeightKg => Items.Sum(item => item.WeightKg);

    public TimeSpan Duration => StartedAt is { } started ? (ClosedAt ?? Now) - started : TimeSpan.Zero;

    private DateTime Now => _clock.GetLocalNow().DateTime;

    public bool Contains(string trackingNumber) => Items.Any(item => item.TrackingNumber == trackingNumber);

    /// <summary>The limit that is in Settings now. A bag with parcels in it keeps the one it has.</summary>
    public void UseLimit(int limit)
    {
        if (Items.Count == 0 && Limit != limit)
        {
            Limit = limit;
            OnPropertyChanged(nameof(Fill));
        }
    }

    public void Add(string trackingNumber, string city, double weightKg)
    {
        Items.Insert(0, new BagLine(trackingNumber, city, weightKg, Scanned(), IsRejected: false));
        OnPropertyChanged(nameof(Fill));
        OnPropertyChanged(nameof(TotalWeightKg));
    }

    public void Remove(BagLine item)
    {
        if (!Items.Remove(item))
        {
            return;
        }

        OnPropertyChanged(nameof(Fill));
        OnPropertyChanged(nameof(TotalWeightKg));
        if (Items.Count == 0 && _rejected.Count == 0)
        {
            // Nothing is left of the first scan, so the next one starts the bag.
            StartedAt = null;
            OnPropertyChanged(nameof(StartedAt));
        }
    }

    public void RejectDuplicate(string trackingNumber) => Reject(trackingNumber, Duplicate);

    public void RejectUnknown(string trackingNumber) => Reject(trackingNumber, Unknown);

    public void Close() => ClosedAt = Now;

    /// <summary>For the grouped list. A group without lines is left out, so an empty bag shows the list's EmptyView.</summary>
    public IEnumerable<BagGroup> Groups()
    {
        if (Items.Count > 0)
        {
            yield return new BagGroup($"In the bag ({Items.Count})", Items);
        }

        if (_rejected.Count > 0)
        {
            yield return new BagGroup($"Rejected ({_rejected.Count})", _rejected);
        }
    }

    /// <summary>One line for each label and reason, with the latest time and the number of times: a label may be read again and again.</summary>
    private void Reject(string trackingNumber, string reason)
    {
        var times = _rejected.Find(line => line.TrackingNumber == trackingNumber && line.Detail == reason)?.Times ?? 0;
        _rejected.RemoveAll(line => line.TrackingNumber == trackingNumber && line.Detail == reason);
        _rejected.Insert(0, new BagLine(trackingNumber, reason, 0, Scanned(), IsRejected: true, times + 1));
    }

    /// <summary>The time of this scan, which starts the bag when it is the first.</summary>
    private DateTime Scanned()
    {
        var now = Now;
        if (StartedAt is null)
        {
            StartedAt = now;
            OnPropertyChanged(nameof(StartedAt));
        }

        return now;
    }

    private IEnumerable<BagLine> Labels(string reason) => _rejected.Where(line => line.Detail == reason);

    private string Describe(string reason)
    {
        var (labels, times) = (Labels(reason).Count(), Labels(reason).Sum(line => line.Times));
        return labels == 0 ? "None" : $"{labels} {(labels == 1 ? "label" : "labels")}, refused {(times == 1 ? "once" : $"{times} times")}";
    }
}
