using System.Globalization;
using System.Text;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>A day's intake records as a CSV file that a spreadsheet opens: UTF-8 with its mark, and Windows line ends.</summary>
public static class IntakeReport
{
    public static byte[] ToCsv(IEnumerable<IntakeRecord> records)
    {
        var text = new StringBuilder("Time,TrackingNumber,Condition,Latitude,Longitude,AccuracyMetres,Photo\r\n");
        foreach (var record in records)
        {
            text.Append(CultureInfo.InvariantCulture, $"{record.ReceivedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss},{record.TrackingNumber},{record.Condition},");
            text.Append(CultureInfo.InvariantCulture, $"{record.Latitude:F6},{record.Longitude:F6},{record.AccuracyMetres:F0},{(record.PhotoFile is null ? "no" : "yes")}\r\n");
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }
}
