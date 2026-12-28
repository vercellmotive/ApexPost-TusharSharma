extern alias branch;

using branch::ApexPost.Branch.Models;

namespace ApexPost.UnitTests.BranchApp;

public class DispatchBagTests
{
    private const string First = "APX-10000001";
    private const string Second = "APX-10000002";

    private readonly TestClock _clock = new();
    private readonly DispatchBag _bag;

    public DispatchBagTests() => _bag = new DispatchBag(3, _clock);

    [Fact]
    public void A_new_bag_has_not_started()
    {
        _clock.Advance(minutes: 5);

        Assert.Null(_bag.StartedAt);
        Assert.Equal(TimeSpan.Zero, _bag.Duration);
        Assert.Empty(_bag.Groups());
    }

    [Fact]
    public void The_bag_starts_with_its_first_parcel_and_not_when_the_page_was_opened()
    {
        _clock.Advance(minutes: 4);
        _bag.Add(First, "Sydney", 1.5);
        _clock.Advance(minutes: 2);
        _bag.Add(Second, "Perth", 2);
        _clock.Advance(minutes: 1);
        _bag.Close();

        Assert.Equal(_bag.Items[^1].ScannedAt, _bag.StartedAt);
        Assert.Equal(TimeSpan.FromMinutes(3), _bag.Duration);
    }

    [Fact]
    public void A_refused_first_scan_starts_the_bag_too()
    {
        _clock.Advance(minutes: 4);
        _bag.RejectUnknown(First);

        Assert.Equal(_clock.Now, _bag.StartedAt);
    }

    [Fact]
    public void A_bag_that_is_emptied_again_starts_with_the_next_scan()
    {
        _bag.Add(First, "Sydney", 1.5);
        _bag.Remove(_bag.Items[0]);
        Assert.Null(_bag.StartedAt);

        _clock.Advance(minutes: 9);
        _bag.Add(Second, "Perth", 2);
        Assert.Equal(_clock.Now, _bag.StartedAt);
    }

    [Fact]
    public void An_empty_bag_takes_a_new_limit_and_a_bag_with_parcels_keeps_its_own()
    {
        _bag.UseLimit(2);
        Assert.Equal(2, _bag.Limit);

        _bag.Add(First, "Sydney", 1.5);
        _bag.UseLimit(50);
        Assert.Equal(2, _bag.Limit);
    }

    [Fact]
    public void The_bag_is_full_at_its_limit()
    {
        _bag.UseLimit(2);
        _bag.Add(First, "Sydney", 1.5);
        Assert.False(_bag.Fill.IsFull);

        _bag.Add(Second, "Perth", 2);
        Assert.True(_bag.Fill.IsFull);
        Assert.Equal(3.5, _bag.TotalWeightKg);
    }

    [Fact]
    public void A_label_refused_three_times_is_one_line_that_says_three_times()
    {
        _bag.Add(First, "Sydney", 1.5);
        for (var time = 0; time < 3; time++)
        {
            _clock.Advance(minutes: 1);
            _bag.RejectDuplicate(First);
        }

        var line = Assert.Single(_bag.Rejected);
        Assert.Equal(3, line.Times);
        Assert.Equal("Refused 3 times", line.Repeated);
        Assert.Equal(_clock.Now, line.ScannedAt);
        Assert.Equal(1, _bag.DuplicatesRejected);
        Assert.Equal("1 label, refused 3 times", _bag.DuplicatesText);
        Assert.Equal("None", _bag.UnknownText);
    }

    [Fact]
    public void Duplicates_and_unknown_numbers_are_counted_apart()
    {
        _bag.Add(First, "Sydney", 1.5);
        _bag.RejectDuplicate(First);
        _bag.RejectUnknown("APX-99999998");
        _bag.RejectUnknown("APX-99999999");

        Assert.Equal("1 label, refused once", _bag.DuplicatesText);
        Assert.Equal("2 labels, refused 2 times", _bag.UnknownText);
        Assert.Equal(["In the bag (1)", "Rejected (3)"], _bag.Groups().Select(group => group.Name));
        Assert.All(_bag.Rejected, line => Assert.Null(line.Repeated));
    }

    /// <summary>A clock that only moves when the test says so, in a time zone that is not UTC.</summary>
    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset _utc = new(2026, 12, 28, 6, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(5.5), "Test", "Test");

        public DateTime Now => GetLocalNow().DateTime;

        public override DateTimeOffset GetUtcNow() => _utc;

        public void Advance(int minutes) => _utc = _utc.AddMinutes(minutes);
    }
}
