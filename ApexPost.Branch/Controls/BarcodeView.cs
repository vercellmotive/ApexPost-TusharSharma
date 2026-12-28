using ZXing;
using ZXing.Common;

namespace ApexPost.Branch.Controls;

/// <summary>
/// A QR code or a Code 128 barcode of <see cref="Value"/>. The barcode library encodes it, and this view draws the modules
/// with whole device pixels, so they stay sharp. The library's own view, BarcodeGeneratorView, is not used, because on
/// Windows it throws for a Code 128 that has no size yet, and draws none afterwards.
/// </summary>
public sealed partial class BarcodeView : GraphicsView, IDrawable
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(string), typeof(BarcodeView), propertyChanged: (bindable, _, _) => ((BarcodeView)bindable).Encode());

    public static readonly BindableProperty IsQrCodeProperty = BindableProperty.Create(
        nameof(IsQrCode), typeof(bool), typeof(BarcodeView), false, propertyChanged: (bindable, _, _) => ((BarcodeView)bindable).Encode());

    /// <summary>
    /// The empty edge, in modules, that the two standards ask for: 4 around a QR code and 10 beside a Code 128. Without it a
    /// scanner does not see where the code starts.
    /// </summary>
    private const int QrEdge = 4;
    private const int BarsEdge = 10;

    private BitMatrix? _modules;

    public BarcodeView() => Drawable = this;

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>True for a QR code, false for Code 128.</summary>
    public bool IsQrCode
    {
        get => (bool)GetValue(IsQrCodeProperty);
        set => SetValue(IsQrCodeProperty, value);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);
        if (_modules is not { } modules)
        {
            return;
        }

        // A module of 2.4 pixels would be blurred at its edges, so each one is as many whole pixels as fit.
        var density = (float)DeviceDisplay.MainDisplayInfo.Density;
        var size = IsQrCode ? Math.Min(dirtyRect.Width, dirtyRect.Height) : dirtyRect.Width;
        var module = Math.Max(1, MathF.Floor(size * density / (modules.Width + (2 * (IsQrCode ? QrEdge : BarsEdge))))) / density;
        var height = IsQrCode ? module : dirtyRect.Height;
        var left = MathF.Round((dirtyRect.Width - (module * modules.Width)) / 2 * density) / density;
        var top = IsQrCode ? MathF.Round((dirtyRect.Height - (module * modules.Height)) / 2 * density) / density : 0;

        // All modules in one shape. Drawn one by one they would show fine lines between them, because Android smooths every edge.
        var shape = new PathF();
        for (var row = 0; row < modules.Height; row++)
        {
            for (var start = 0; start < modules.Width; start++)
            {
                var end = start;
                while (end < modules.Width && modules[end, row])
                {
                    end++;
                }

                if (end > start)
                {
                    shape.AppendRectangle(left + (start * module), top + (row * module), (end - start) * module, height);
                    start = end;
                }
            }
        }

        canvas.Antialias = false;
        canvas.FillColor = Colors.Black;
        canvas.FillPath(shape);
    }

    /// <summary>One cell of the matrix per module, and no edge: Draw leaves that free.</summary>
    private void Encode()
    {
        _modules = string.IsNullOrEmpty(Value)
            ? null
            : new MultiFormatWriter().encode(
                Value,
                IsQrCode ? BarcodeFormat.QR_CODE : BarcodeFormat.CODE_128,
                0,
                1,
                new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = 0 });
        Invalidate();
    }
}
