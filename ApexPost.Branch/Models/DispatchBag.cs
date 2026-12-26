using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

/// <summary>One line of the bag page: a parcel in the bag, or a scan that was refused with the reason.</summary>
public sealed record BagLine(string TrackingNumber, string Detail, double WeightKg, DateTime ScannedAt, bool IsRejected);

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
/// A bag of parcels on its way out: what is in it, what was refused, and when it was opened and closed. The scanner page, the
/// bag page and the summary page hand this one object to each other with ShellNavigationQueryParameters.
/// </summary>
public sealed partial class DispatchBag(int limit) : ObservableObject
{
    private const string Duplicate = "Already in this bag";
    private const string Unknown = "No shipment has this number";

    private readonly List<BagLine> _rejected = [];

    public int Limit { get; } = limit;

    public DateTime StartedAt { get; } = DateTime.Now;

    public DateTime? ClosedAt { get; private set; }

    public ObservableCollection<BagLine> Items { get; } = [];

    public IReadOnlyList<BagLine> Rejected => _rejected;

    public int DuplicatesRejected => _rejected.Count(line => line.Detail == Duplicate);

    public int UnknownRejected => _rejected.Count(line => line.Detail == Unknown);

    public BagFill Fill => new(Items.Count, Limit);

    public double TotalWeightKg => Items.Sum(item => item.WeightKg);

    public TimeSpan Duration => (ClosedAt ?? DateTime.Now) - StartedAt;

    public bool Contains(string trackingNumber) => Items.Any(item => item.TrackingNumber == trackingNumber);

    public void Add(string trackingNumber, string city, double weightKg)
    {
        Items.Insert(0, new BagLine(trackingNumber, city, weightKg, DateTime.Now, IsRejected: false));
        OnPropertyChanged(nameof(Fill));
        OnPropertyChanged(nameof(TotalWeightKg));
    }

    public void Remove(BagLine item)
    {
        if (Items.Remove(item))
        {
            OnPropertyChanged(nameof(Fill));
            OnPropertyChanged(nameof(TotalWeightKg));
        }
    }

    public void RejectDuplicate(string trackingNumber) => Reject(trackingNumber, Duplicate);

    public void RejectUnknown(string trackingNumber) => Reject(trackingNumber, Unknown);

    public void Close() => ClosedAt = DateTime.Now;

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

    /// <summary>One line for each label and reason, with the latest time: a label left in view may be read again and again.</summary>
    private void Reject(string trackingNumber, string reason)
    {
        _rejected.RemoveAll(line => line.TrackingNumber == trackingNumber && line.Detail == reason);
        _rejected.Insert(0, new BagLine(trackingNumber, reason, 0, DateTime.Now, IsRejected: true));
    }
}
