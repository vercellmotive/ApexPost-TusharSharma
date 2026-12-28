using ApexPost.Branch.Models;

namespace ApexPost.Branch.Controls;

/// <summary>The printable label of a shipment, its BindingContext. The details page and the label page both show it.</summary>
public partial class LabelView : ContentView, IPictureSource
{
    public LabelView() => InitializeComponent();

    public async Task<Stream?> DrawAsync() => await this.CaptureAsync() is { } picture ? await picture.OpenReadAsync() : null;
}
