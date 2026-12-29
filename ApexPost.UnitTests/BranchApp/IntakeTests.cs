extern alias branch;

using System.Globalization;
using System.Text;
using branch::ApexPost.Branch.Models;
using branch::ApexPost.Branch.Services;

namespace ApexPost.UnitTests.BranchApp;

/// <summary>What surrounds an intake: the tracking number, the photo's metadata, the refused permission and the report.</summary>
public class IntakeTests
{
    // Start; APP0 (JFIF); APP1 with a place; APP2 with a colour profile; a comment; the scan with a plain FF and a restart; end; a trailer.
    private static readonly byte[] Jfif = [0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46];
    private static readonly byte[] Exif = [0xFF, 0xE1, 0x00, 0x08, .. "GPS=18"u8];
    private static readonly byte[] Profile = [0xFF, 0xE2, 0x00, 0x0E, .. "ICC_PROFILE\0"u8];
    private static readonly byte[] Comment = [0xFF, 0xFE, 0x00, 0x05, .. "Pun"u8];
    private static readonly byte[] Scan = [0xFF, 0xDA, 0x00, 0x03, 0x01, 0x11, 0xFF, 0x00, 0x22, 0xFF, 0xD0, 0x33];

    [Theory]
    [InlineData("apx-12345678", "APX-12345678")]
    [InlineData("12345678", "APX-12345678")]
    [InlineData("APX 1234 5678 99", "APX-12345678")]
    [InlineData("hello", "")]
    [InlineData(null, "")]
    public void Typing_leads_towards_a_tracking_number(string? typed, string expected) =>
        Assert.Equal(expected, ShipmentRules.TowardsTrackingNumber(typed));

    [Theory]
    [InlineData("APX-12345678", true)]
    [InlineData("APX-12345678\n", false)]
    [InlineData("APX-١٢٣٤٥٦٧٨", false)]
    [InlineData("apx-12345678", false)]
    [InlineData(null, false)]
    public void Only_the_whole_shape_is_a_tracking_number(string? text, bool expected) =>
        Assert.Equal(expected, ShipmentRules.IsTrackingNumber(text));

    [Fact]
    public void Metadata_goes_and_the_picture_stays_byte_for_byte()
    {
        byte[] photo = [0xFF, 0xD8, .. Jfif, .. Exif, .. Profile, .. Comment, .. Scan, 0xFF, 0xD9, .. "trailer of a phone"u8];

        Assert.Equal<byte>([0xFF, 0xD8, .. Jfif, .. Profile, .. Scan, 0xFF, 0xD9], JpegMetadata.Remove(photo)!);
    }

    [Fact]
    public void A_file_that_is_no_whole_JPEG_gives_nothing()
    {
        Assert.Null(JpegMetadata.Remove("not a picture"u8));
        Assert.Null(JpegMetadata.Remove([0xFF, 0xD8, .. Jfif, .. Scan]));
        Assert.Null(JpegMetadata.Remove([0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF, 0x00]));
        Assert.Null(JpegMetadata.Remove([]));
    }

    [Theory]
    [InlineData(true, false, true, PermissionRefusal.Once)] // "Don't allow" for the first time
    [InlineData(false, true, true, PermissionRefusal.ForGood)] // "Don't allow" for the second time
    [InlineData(false, false, true, PermissionRefusal.NotAnswered)] // the question was closed
    [InlineData(true, true, true, PermissionRefusal.Once)] // closed after an earlier refusal
    [InlineData(false, false, false, PermissionRefusal.ForGood)] // Windows
    public void A_closed_question_is_not_taken_for_a_refusal_for_good(bool wantsReason, bool refusedBefore, bool asksAgain, PermissionRefusal expected) =>
        Assert.Equal(expected, PermissionRefusals.Read(wantsReason, refusedBefore, asksAgain));

    [Fact]
    public void The_report_reads_the_same_whatever_the_language_of_the_device()
    {
        var language = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            var received = new DateTimeOffset(new DateTime(2026, 12, 28, 9, 5, 0, DateTimeKind.Local));
            var file = IntakeReport.ToCsv(
            [
                new IntakeRecord { TrackingNumber = "APX-10000001", ReceivedAt = received, Condition = ParcelCondition.Wet, Latitude = 18.5204, Longitude = 73.8567, AccuracyMetres = 12.4, PhotoFile = "a.jpg" },
                new IntakeRecord { TrackingNumber = "APX-10000002", ReceivedAt = received },
            ]);

            Assert.Equal(Encoding.UTF8.GetPreamble(), file[..3]);
            Assert.Equal(
                "Time,TrackingNumber,Condition,Latitude,Longitude,AccuracyMetres,Photo\r\n"
                + "2026-12-28 09:05:00,APX-10000001,Wet,18.520400,73.856700,12,yes\r\n"
                + "2026-12-28 09:05:00,APX-10000002,Good,,,,no\r\n",
                Encoding.UTF8.GetString(file[3..]));
        }
        finally
        {
            CultureInfo.CurrentCulture = language;
        }
    }
}
