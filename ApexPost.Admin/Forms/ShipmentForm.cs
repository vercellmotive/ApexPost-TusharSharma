using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using ApexPost.Client;

namespace ApexPost.Admin.Forms;

/// <summary>
/// The create and edit form. Its rules mirror the API's so most mistakes are caught before a request is sent, but the
/// API decides: anything it refuses comes back as ValidationProblemDetails and is shown next to the same fields.
/// </summary>
public sealed class ShipmentForm
{
    [Required(ErrorMessage = "Enter the tracking number.")]
    [RegularExpression(@"^APX-\d{8}$", ErrorMessage = "Use APX- followed by eight digits, such as APX-10000001.")]
    public string? TrackingNumber { get; set; }

    [Required(ErrorMessage = "Enter the origin branch code.")]
    [StringLength(10, MinimumLength = 1)]
    public string? OriginBranchCode { get; set; }

    [Required(ErrorMessage = "Enter the recipient's name.")]
    [StringLength(100, MinimumLength = 2)]
    public string? RecipientName { get; set; }

    [Required(ErrorMessage = "Enter the recipient's phone number.")]
    [StringLength(20)]
    public string? RecipientPhone { get; set; }

    [Required(ErrorMessage = "Enter the delivery address.")]
    [StringLength(200, MinimumLength = 3)]
    public string? RecipientAddress { get; set; }

    [Required(ErrorMessage = "Enter the city.")]
    [StringLength(100, MinimumLength = 2)]
    public string? City { get; set; }

    [Required(ErrorMessage = "Enter the weight in kilograms.")]
    [Range(0.1, 70, ErrorMessage = "The weight must be between 0.1 and 70 kg.")]
    public decimal? WeightKg { get; set; }

    public static ShipmentForm From(ShipmentResponse shipment)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        return new ShipmentForm
        {
            TrackingNumber = shipment.TrackingNumber,
            OriginBranchCode = shipment.OriginBranchCode,
            RecipientName = shipment.Recipient.Name,
            RecipientPhone = shipment.Recipient.Phone,
            RecipientAddress = shipment.Recipient.Address,
            City = shipment.Recipient.City,
            WeightKg = decimal.Parse(shipment.WeightKg.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
        };
    }

    public CreateShipmentRequest ToCreateRequest() => new()
    {
        TrackingNumber = Text(TrackingNumber).ToUpperInvariant(),
        OriginBranchCode = Text(OriginBranchCode).ToUpperInvariant(),
        RecipientName = Text(RecipientName),
        RecipientPhone = Text(RecipientPhone),
        RecipientAddress = Text(RecipientAddress),
        City = Text(City),
        WeightKg = (double)(WeightKg ?? 0),
    };

    public UpdateShipmentRequest ToUpdateRequest() => new()
    {
        RecipientName = Text(RecipientName),
        RecipientPhone = Text(RecipientPhone),
        RecipientAddress = Text(RecipientAddress),
        City = Text(City),
        WeightKg = (double)(WeightKg ?? 0),
    };

    private static string Text(string? value) => value?.Trim() ?? string.Empty;
}

/// <summary>How dates, statuses and scan types look in the panel.</summary>
public static partial class Display
{
    /// <summary>
    /// The API's rule (ApexPost.Tracking, <c>Shipment.CanBeDeleted</c>): only a shipment still in Created status can be
    /// deleted. The panel offers Delete only then. The API stays the authority: if a courier moves the shipment while the
    /// page is open, the API answers 409 and the page shows why.
    /// </summary>
    public static bool CanDelete(ShipmentStatus status) => status == ShipmentStatus.Created;

    /// <summary>Delivered and Failed are final: the API refuses any change to the details with 409.</summary>
    public static bool IsClosed(ShipmentStatus status) => status is ShipmentStatus.Delivered or ShipmentStatus.Failed;

    /// <summary>
    /// API messages name statuses by their enum values ("is InTransit"), which suits API clients. In the panel the
    /// multi-word ones read as words ("is in transit"). The text stays plain text: Blazor still encodes it.
    /// </summary>
    public static string? InWords(string? apiText) =>
        string.IsNullOrEmpty(apiText) ? apiText : StatusNames().Replace(apiText, match => match.Value switch
        {
            nameof(ShipmentStatus.PickedUp) => "picked up",
            nameof(ShipmentStatus.InTransit) => "in transit",
            _ => "out for delivery",
        });

    [GeneratedRegex(@"\b(PickedUp|InTransit|OutForDelivery)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex StatusNames();

    public static string Time(DateTimeOffset value) => value.ToUniversalTime().ToString("d MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);

    public static string Status(ShipmentStatus status) => status switch
    {
        ShipmentStatus.PickedUp => "Picked up",
        ShipmentStatus.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        _ => status.ToString(),
    };

    public static string StatusCss(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Created => "text-bg-secondary",
        ShipmentStatus.PickedUp or ShipmentStatus.InTransit => "text-bg-info",
        ShipmentStatus.OutForDelivery => "text-bg-primary",
        ShipmentStatus.Delivered => "text-bg-success",
        ShipmentStatus.Failed => "text-bg-danger",
        _ => "text-bg-light",
    };

    public static string ScanType(ScanType type) => type == Client.ScanType.InTransit ? "In transit" : type.ToString();

    public static string Weight(double kilograms) => kilograms.ToString("0.###", CultureInfo.InvariantCulture) + " kg";

    /// <summary>The journey in order. Failed is the alternative end to Delivered.</summary>
    public static IReadOnlyList<ShipmentStatus> Journey { get; } =
        [ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered];
}
