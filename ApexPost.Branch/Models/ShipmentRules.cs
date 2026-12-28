using System.Globalization;
using System.Text.RegularExpressions;

namespace ApexPost.Branch.Models;

/// <summary>
/// What the app may check before it asks the API: the shape of a tracking number, and what a CSV row needs to be worth
/// sending. They are the limits in the API's contract. The API stays the judge: its answer is shown whatever this says.
/// </summary>
public static partial class ShipmentRules
{
    public const string TrackingPrefix = "APX-";
    public const int TrackingLength = 12;
    public const double MinimumWeightKg = 0.1;
    public const double MaximumWeightKg = 70;

    public static bool IsTrackingNumber(string? text) => text is not null && TrackingNumber().IsMatch(text);

    /// <summary>8 to 15 digits, and otherwise only the signs people put between them.</summary>
    public static bool IsPhoneNumber(string text) =>
        text.Length <= 20 && text.Count(char.IsAsciiDigit) is >= 8 and <= 15 && text.All(sign => char.IsAsciiDigit(sign) || "+ -().".Contains(sign, StringComparison.Ordinal));

    /// <summary>
    /// The text as far as it can be the start of a tracking number: upper case, APX-, then at most eight digits. Digits typed
    /// without the prefix get it, so a number can be entered from the numeric keyboard.
    /// </summary>
    public static string TowardsTrackingNumber(string? text)
    {
        var result = string.Empty;
        foreach (var sign in (text ?? string.Empty).ToUpper(CultureInfo.InvariantCulture))
        {
            if (result.Length < TrackingPrefix.Length && sign == TrackingPrefix[result.Length])
            {
                result += sign;
            }
            else if (char.IsAsciiDigit(sign) && result.Length < TrackingLength)
            {
                result = (result.Length < TrackingPrefix.Length ? TrackingPrefix : result) + sign;
            }
        }

        return result;
    }

    // \z and [0-9], because $ would let a line break through and \d digits of other scripts.
    [GeneratedRegex(@"\AAPX-[0-9]{8}\z", RegexOptions.CultureInvariant)]
    private static partial Regex TrackingNumber();
}
