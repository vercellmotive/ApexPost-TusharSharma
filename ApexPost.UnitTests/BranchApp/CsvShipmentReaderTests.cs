extern alias branch;
extern alias api;

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using branch::ApexPost.Branch.Models;
using branch::ApexPost.Branch.Services;
using ApiRequest = api::ApexPost.Api.Contracts.CreateShipmentRequest;

namespace ApexPost.UnitTests.BranchApp;

public class CsvShipmentReaderTests
{
    private const string Header = "trackingNumber,recipientName,recipientPhone,recipientAddress,city,weightKg,originBranchCode";

    [Fact]
    public void A_good_row_becomes_a_request()
    {
        var row = Assert.Single(Read("apx-90000001,Asha Example,+91 20 5550 1001,\"12 Sample Road, Kothrud\",Pune,1.25,b001"));

        Assert.Equal(CsvRowState.Ready, row.State);
        Assert.Equal(2, row.Line);
        Assert.Equal("APX-90000001", row.Request!.TrackingNumber);
        Assert.Equal("12 Sample Road, Kothrud", row.Request.RecipientAddress);
        Assert.Equal("B001", row.Request.OriginBranchCode);
        Assert.Equal(1.25, row.Request.WeightKg);
    }

    [Fact]
    public void The_columns_may_be_in_any_order_and_a_value_may_hold_quotes_and_a_line_break()
    {
        var rows = CsvShipmentReader.Read(
            "City,WeightKg,TrackingNumber,OriginBranchCode,RecipientName,RecipientPhone,RecipientAddress\r\n"
            + "Pune,2,APX-90000001,B001,\"Asha \"\"Ash\"\" Example\",+912055501001,\"12 Sample Road\nKothrud\"\r\n"
            + "Pune,2,APX-90000002,B001,Ben Fictional,+912055501002,4 Demo Lane\r\n",
            maximumRows: 200);

        Assert.Equal("Asha \"Ash\" Example", rows[0].Request!.RecipientName);
        Assert.Equal("12 Sample Road\nKothrud", rows[0].Request!.RecipientAddress);
        Assert.Equal(4, rows[1].Line);
    }

    [Theory]
    [InlineData("APX-1234,Asha Example,+912055501001,1 Road,Pune,1,B001", "The tracking number must be")]
    [InlineData("APX-90000001,,+912055501001,1 Road,Pune,1,B001", "RecipientName is empty")]
    [InlineData("APX-90000001,A,+912055501001,1 Road,Pune,1,B001", "RecipientName must have 2 to 100 characters")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1R,Pune,1,B001", "RecipientAddress must have 3 to 200 characters")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,P,1,B001", "City must have 2 to 100 characters")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Pune,1,B0010020030", "OriginBranchCode must have 1 to 10 characters")]
    [InlineData("APX-90000001,Asha Example,12345,1 Road,Pune,1,B001", "The phone number must have")]
    [InlineData("APX-90000001,Asha Example,020.5550.1001,1 Road,Pune,1,B001", "The phone number must have")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Pune,heavy,B001", "is not a number")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Pune,NaN,B001", "is not a number")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Pune,Infinity,B001", "is not a number")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Pune,120,B001", "The weight must be 0.1 to 70 kg")]
    [InlineData("APX-90000001,Asha Example,+912055501001,1 Road,Sector 5,Pune,1,B001", "Has 8 values")]
    public void A_bad_row_says_what_is_wrong_and_has_nothing_to_send(string line, string reason)
    {
        var row = Assert.Single(Read(line));

        Assert.Equal(CsvRowState.Invalid, row.State);
        Assert.Contains(reason, row.Reason);
        Assert.Null(row.Request);
        Assert.False(row.CanBeSent);
    }

    [Fact]
    public void A_number_twice_in_the_file_is_refused_the_second_time()
    {
        var rows = Read(
            "APX-90000001,Asha Example,+912055501001,1 Road,Pune,1,B001",
            "APX-90000001,Ben Fictional,+912055501002,2 Road,Pune,1,B001");

        Assert.Equal(CsvRowState.Ready, rows[0].State);
        Assert.Equal("The same tracking number is on line 2.", rows[1].Reason);
    }

    [Theory]
    [InlineData("", "empty")]
    [InlineData("trackingNumber,city\nAPX-90000001,Pune", "Missing: OriginBranchCode")]
    [InlineData(Header, "no shipments")]
    [InlineData(Header + "\nAPX-90000001,\"Asha", "never closed")]
    public void A_file_that_cannot_be_used_says_why(string text, string reason) =>
        Assert.Contains(reason, Assert.Throws<FormatException>(() => CsvShipmentReader.Read(text, 200)).Message);

    [Fact]
    public void A_file_with_too_many_rows_is_refused_as_a_whole()
    {
        var text = Header + "\n" + string.Join("\n", Enumerable.Range(1, 3).Select(number => $"APX-9000000{number},Asha Example,+912055501001,1 Road,Pune,1,B001"));

        Assert.Equal(3, CsvShipmentReader.Read(text, 3).Count);
        Assert.Contains("At most 2", Assert.Throws<FormatException>(() => CsvShipmentReader.Read(text, 2)).Message);
    }

    /// <summary>The file for the demo, as WEEK9-DESIGN.md and the README describe it.</summary>
    [Fact]
    public void The_sample_file_has_eight_rows_to_send_and_six_with_six_different_reasons()
    {
        var rows = CsvShipmentReader.Read(File.ReadAllText(SampleFile()), 200);

        Assert.Equal(14, rows.Count);
        Assert.Equal(8, rows.Count(row => row.State == CsvRowState.Ready));
        Assert.Equal(6, rows.Where(row => row.State == CsvRowState.Invalid).Select(row => row.Reason).Distinct().Count());
    }

    /// <summary>
    /// The app's limits are a copy of the API's, so this holds them together: whatever single value is put in an otherwise good row,
    /// the app calls it valid exactly when the API's own rules do.
    /// </summary>
    [Theory]
    [InlineData("RecipientName", "A", "Al", "", "x*100", "x*101")]
    [InlineData("RecipientAddress", "12", "12a", "x*200", "x*201")]
    [InlineData("City", "P", "Pu", "x*100", "x*101")]
    [InlineData("OriginBranchCode", "B", "x*10", "x*11", "")]
    [InlineData("RecipientPhone", "1234567", "12345678", "+123456789012345", "1234567890123456", "+61 (2) 5550 1234", "61+25550123", "020.5550.1234", "--12345678", "12  345678", "abc12345678")]
    [InlineData("WeightKg", "0.1", "0.09", "70", "70.01", "0", "-1", "1e1")]
    [InlineData("TrackingNumber", "APX-12345678", "APX-1234567", "APX-123456789", "ABC-12345678", "APX-1234567a")]
    public void The_app_and_the_API_agree_on_a_value(string column, params string[] values)
    {
        foreach (var value in values.Select(value => value.StartsWith("x*", StringComparison.Ordinal) ? new string('x', int.Parse(value[2..], CultureInfo.InvariantCulture)) : value))
        {
            var good = new Dictionary<string, string>
            {
                ["TrackingNumber"] = "APX-90000001",
                ["RecipientName"] = "Asha Example",
                ["RecipientPhone"] = "+61 2 5550 1234",
                ["RecipientAddress"] = "12 Example Lane",
                ["City"] = "Pune",
                ["WeightKg"] = "2.5",
                ["OriginBranchCode"] = "B001",
                [column] = value,
            };
            var request = new ApiRequest
            {
                TrackingNumber = good["TrackingNumber"],
                RecipientName = good["RecipientName"],
                RecipientPhone = good["RecipientPhone"],
                RecipientAddress = good["RecipientAddress"],
                City = good["City"],
                WeightKg = decimal.Parse(good["WeightKg"], NumberStyles.Float, CultureInfo.InvariantCulture),
                OriginBranchCode = good["OriginBranchCode"],
            };
            var acceptedByApi = Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true);

            var row = Assert.Single(CsvShipmentReader.Read($"{string.Join(",", good.Keys)}\n{string.Join(",", good.Values)}", 200));
            Assert.True(acceptedByApi == (row.State == CsvRowState.Ready), $"{column} \"{value}\": the API {(acceptedByApi ? "accepts" : "refuses")} it, the app says {row.State}: {row.Reason}");
        }
    }

    private static IReadOnlyList<CsvRow> Read(params string[] lines) => CsvShipmentReader.Read($"{Header}\n{string.Join("\n", lines)}\n", 200);

    private static string SampleFile()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "samples", "shipments.csv")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder?.FullName ?? throw new FileNotFoundException("samples/shipments.csv"), "samples", "shipments.csv");
    }
}
