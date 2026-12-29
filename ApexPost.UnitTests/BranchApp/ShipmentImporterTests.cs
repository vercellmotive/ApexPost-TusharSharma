extern alias branch;

using ApexPost.Client;
using branch::ApexPost.Branch.Models;
using branch::ApexPost.Branch.Services;

namespace ApexPost.UnitTests.BranchApp;

public class ShipmentImporterTests
{
    private readonly List<string> _sent = [];
    private readonly List<CsvRow> _answered = [];

    [Fact]
    public async Task Every_row_is_sent_in_the_order_of_the_file_and_an_invalid_one_is_not()
    {
        // The page lists the valid rows first, so the order given here is not the order of the file.
        CsvRow[] rows = [Ready(4), Ready(2), Invalid(3)];

        var result = await RunAsync(rows, stop: false);

        Assert.Equal(new ImportResult(ImportEnding.Finished), result);
        Assert.Equal(["APX-00000002", "APX-00000004"], _sent);
        Assert.Equal(2, _answered.Count);
        Assert.Equal(CsvRowState.Invalid, rows[2].State);
    }

    [Fact]
    public async Task Without_the_switch_a_refused_row_does_not_stop_the_others()
    {
        CsvRow[] rows = [Ready(2), Ready(3), Ready(4), Ready(5)];

        var result = await RunAsync(rows, stop: false, fails: new()
        {
            ["APX-00000003"] = new DataServiceException(ServiceErrorKind.Conflict, "It exists."),
            ["APX-00000004"] = new DataServiceException(ServiceErrorKind.Validation, "Not accepted.", new Dictionary<string, string> { ["originBranchCode"] = "Branch B999 does not exist." }),
        });

        Assert.Equal(ImportEnding.Finished, result.Ending);
        Assert.Equal([CsvRowState.Imported, CsvRowState.Duplicate, CsvRowState.Refused, CsvRowState.Imported], rows.Select(row => row.State));
        Assert.Equal("Branch B999 does not exist.", rows[2].Reason);
    }

    [Fact]
    public async Task With_the_switch_the_import_stops_at_a_row_the_API_refuses_and_can_go_on_after_it()
    {
        CsvRow[] rows = [Ready(2), Ready(3), Ready(4)];
        var fails = new Dictionary<string, Exception> { ["APX-00000003"] = new DataServiceException(ServiceErrorKind.Conflict, "It exists.") };

        Assert.Equal(new ImportResult(ImportEnding.Stopped, 3), await RunAsync(rows, stop: true, fails));
        Assert.Equal(CsvRowState.NotSent, rows[2].State);

        Assert.Equal(ImportEnding.Finished, (await RunAsync(rows, stop: true, fails)).Ending);
        Assert.Equal(["APX-00000002", "APX-00000003", "APX-00000004"], _sent);
    }

    [Fact]
    public async Task With_the_switch_the_import_stops_at_a_row_that_is_not_valid()
    {
        CsvRow[] rows = [Ready(2), Invalid(3), Ready(4)];

        Assert.Equal(new ImportResult(ImportEnding.Stopped, 3), await RunAsync(rows, stop: true));
        Assert.Equal(["APX-00000002"], _sent);
    }

    [Fact]
    public async Task An_error_after_the_last_row_to_send_stops_nothing()
    {
        CsvRow[] rows = [Ready(2), Invalid(3)];

        Assert.Equal(ImportEnding.Finished, (await RunAsync(rows, stop: true)).Ending);
    }

    [Fact]
    public async Task Cancel_breaks_off_the_call_that_is_on_its_way()
    {
        CsvRow[] rows = [Ready(2), Ready(3), Ready(4)];
        using var cancel = new CancellationTokenSource();
        var calls = 0;

        var import = ShipmentImporter.RunAsync(rows, stopAtFirstError: false, SlowFromTheSecond, _answered.Add, cancel.Token);
        await cancel.CancelAsync();
        var result = await import.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(ImportEnding.Cancelled, result.Ending);
        Assert.Equal(2, calls);
        Assert.Equal([CsvRowState.Imported, CsvRowState.NoAnswer, CsvRowState.NotSent], rows.Select(row => row.State));
        Assert.Contains("may have been created", rows[1].Reason);
        Assert.True(rows[1].CanBeSent);
        Assert.Single(_answered);

        Task SlowFromTheSecond(CreateShipmentRequest request, CancellationToken token) =>
            ++calls == 1 ? Task.CompletedTask : Task.Delay(Timeout.Infinite, token);
    }

    [Theory]
    [InlineData(ServiceErrorKind.Unreachable, CsvRowState.NoAnswer)]
    [InlineData(ServiceErrorKind.Server, CsvRowState.NoAnswer)]
    [InlineData(ServiceErrorKind.TooManyRequests, CsvRowState.NotSent)]
    [InlineData(ServiceErrorKind.SessionExpired, CsvRowState.NotSent)]
    public async Task A_server_that_gives_no_answer_ends_the_import_and_the_rest_can_be_sent_again(ServiceErrorKind kind, CsvRowState state)
    {
        CsvRow[] rows = [Ready(2), Ready(3), Ready(4)];

        await Assert.ThrowsAsync<DataServiceException>(() => RunAsync(rows, stop: false, new() { ["APX-00000003"] = new DataServiceException(kind, "No.") }));

        Assert.Equal([CsvRowState.Imported, state, CsvRowState.NotSent], rows.Select(row => row.State));
        Assert.True(rows[1].CanBeSent);
    }

    private static CsvRow Ready(int line) => new(line, $"APX-{line:00000000}", "Somebody", new CreateShipmentRequest { TrackingNumber = $"APX-{line:00000000}" }, null);

    private static CsvRow Invalid(int line) => new(line, "APX-1", "Somebody", null, "The tracking number must be APX- and 8 digits.");

    private Task<ImportResult> RunAsync(CsvRow[] rows, bool stop, Dictionary<string, Exception>? fails = null) =>
        ShipmentImporter.RunAsync(
            rows,
            stop,
            (request, _) =>
            {
                _sent.Add(request.TrackingNumber);
                return fails?.TryGetValue(request.TrackingNumber, out var exception) == true ? Task.FromException(exception) : Task.CompletedTask;
            },
            _answered.Add,
            CancellationToken.None);
}
