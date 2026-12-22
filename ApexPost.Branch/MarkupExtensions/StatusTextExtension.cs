using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.MarkupExtensions;

/// <summary>
/// A status name written in XAML: <c>{ext:StatusText InTransit}</c> gives "In transit". The dashboard's cards use the
/// same words as the badges and filter chips, and a status the API does not have fails the build instead of showing.
/// </summary>
[ContentProperty(nameof(Status))]
[AcceptEmptyServiceProvider]
public sealed class StatusTextExtension : IMarkupExtension<string>
{
    public ShipmentStatus Status { get; set; }

    /// <summary>Text around the name, with {0} where it goes. Optional.</summary>
    public string Format { get; set; } = "{0}";

    public string ProvideValue(IServiceProvider serviceProvider) =>
        string.Format(System.Globalization.CultureInfo.CurrentCulture, Format, StatusNames.For(Status));

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
