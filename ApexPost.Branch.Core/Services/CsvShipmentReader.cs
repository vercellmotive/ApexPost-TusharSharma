using System.Globalization;
using System.Text;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Reads a customer's CSV file: a header row with the column names in any order, then one shipment a row. Values may be in
/// double quotes, and then hold commas, line breaks and doubled quotes (RFC 4180). Each row is checked for what the app can
/// know without the API. The first reason found is the one shown.
/// </summary>
public static class CsvShipmentReader
{
    public static readonly IReadOnlyList<string> Columns =
        ["TrackingNumber", "OriginBranchCode", "RecipientName", "RecipientPhone", "RecipientAddress", "City", "WeightKg"];

    /// <exception cref="FormatException">The file as a whole cannot be used. The message says why.</exception>
    public static IReadOnlyList<CsvRow> Read(string text, int maximumRows)
    {
        ArgumentNullException.ThrowIfNull(text);
        var records = Split(text).Where(record => record.Values.Exists(value => value.Length > 0)).ToList();
        if (records.Count == 0)
        {
            throw new FormatException("The file is empty.");
        }

        var header = records[0].Values;
        var positions = Columns.ToDictionary(column => column, column => header.FindIndex(name => name.Equals(column, StringComparison.OrdinalIgnoreCase)));
        var missing = positions.Where(position => position.Value < 0).Select(position => position.Key).ToList();
        if (missing.Count > 0)
        {
            throw new FormatException($"The first row must name the columns. Missing: {string.Join(", ", missing)}.");
        }

        if (records.Count == 1)
        {
            throw new FormatException("The file has a header row but no shipments.");
        }

        if (records.Count - 1 > maximumRows)
        {
            throw new FormatException($"The file has {records.Count - 1} rows. At most {maximumRows} can be imported at once, so split it.");
        }

        var seen = new Dictionary<string, int>();
        return [.. records.Skip(1).Select(record => Check(record.Line, record.Values, header.Count, positions, seen))];
    }

    private static CsvRow Check(int line, List<string> values, int columns, Dictionary<string, int> positions, Dictionary<string, int> seen)
    {
        string Value(string column) => positions[column] < values.Count ? values[positions[column]] : string.Empty;

        var tracking = Value("TrackingNumber").ToUpperInvariant();
        var summary = string.Join(" · ", new[] { Value("RecipientName"), Value("City") }.Where(value => value.Length > 0));
        var weightText = Value("WeightKg");
        var hasWeight = double.TryParse(weightText, NumberStyles.Float, CultureInfo.InvariantCulture, out var weight) && double.IsFinite(weight);
        var empty = Columns.FirstOrDefault(column => Value(column).Length == 0);
        var badLength = ShipmentRules.TextLengths.FirstOrDefault(rule => Value(rule.Column).Length < rule.Minimum || Value(rule.Column).Length > rule.Maximum);

        var problem =
            values.Count != columns ? $"Has {values.Count} values, but the header names {columns}. A value with a comma needs quotes."
            : empty is not null ? $"{empty} is empty."
            : !ShipmentRules.IsTrackingNumber(tracking) ? "The tracking number must be APX- and 8 digits."
            : seen.TryGetValue(tracking, out var first) ? $"The same tracking number is on line {first}."
            : badLength.Column is not null ? $"{badLength.Column} must have {badLength.Minimum} to {badLength.Maximum} characters."
            : !ShipmentRules.IsPhoneNumber(Value("RecipientPhone")) ? "The phone number must have 8 to 15 digits, with only spaces, hyphens or brackets between them."
            : !hasWeight ? $"The weight \"{weightText}\" is not a number. Use a point, as in 2.5."
            : !ShipmentRules.IsWeight(weight) ? $"The weight must be {ShipmentRules.MinimumWeightKg} to {ShipmentRules.MaximumWeightKg} kg."
            : null;
        seen.TryAdd(tracking, line);

        var request = problem is not null ? null : new CreateShipmentRequest
        {
            TrackingNumber = tracking,
            OriginBranchCode = Value("OriginBranchCode").ToUpperInvariant(),
            RecipientName = Value("RecipientName"),
            RecipientPhone = Value("RecipientPhone"),
            RecipientAddress = Value("RecipientAddress"),
            City = Value("City"),
            WeightKg = weight,
        };
        return new CsvRow(line, tracking, summary, request, problem);
    }

    private static IEnumerable<(int Line, List<string> Values)> Split(string text)
    {
        var values = new List<string>();
        var value = new StringBuilder();
        var quoted = false;
        var line = 1;
        var start = 1;
        for (var index = 0; index < text.Length; index++)
        {
            var sign = text[index];
            if (sign == '\n')
            {
                line++;
            }

            if (quoted)
            {
                if (sign != '"')
                {
                    value.Append(sign);
                }
                else if (index + 1 < text.Length && text[index + 1] == '"')
                {
                    value.Append('"');
                    index++;
                }
                else
                {
                    quoted = false;
                }
            }
            else if (sign == '"')
            {
                quoted = true;
            }
            else if (sign == ',')
            {
                EndValue();
            }
            else if (sign == '\n')
            {
                EndValue();
                yield return (start, values);
                values = [];
                start = line;
            }
            else if (sign is not '\r' and not '\uFEFF')
            {
                value.Append(sign);
            }
        }

        if (quoted)
        {
            throw new FormatException($"The row on line {start} opens a quote that is never closed.");
        }

        if (value.Length > 0 || values.Count > 0)
        {
            EndValue();
            yield return (start, values);
        }

        void EndValue()
        {
            values.Add(value.ToString().Trim());
            value.Clear();
        }
    }
}
