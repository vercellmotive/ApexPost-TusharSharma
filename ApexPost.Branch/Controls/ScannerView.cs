using System.Windows.Input;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>
/// The camera preview that reads codes. It hides the barcode library from the page, and makes the camera view only when
/// <see cref="HasCamera"/> becomes true: without the permission, or on Windows, the library's view would fail.
/// </summary>
public sealed partial class ScannerView : ContentView
{
    public static readonly BindableProperty HasCameraProperty = BindableProperty.Create(
        nameof(HasCamera), typeof(bool), typeof(ScannerView), false, propertyChanged: (bindable, _, _) => ((ScannerView)bindable).Update());

    public static readonly BindableProperty IsScanningProperty = BindableProperty.Create(
        nameof(IsScanning), typeof(bool), typeof(ScannerView), false, propertyChanged: (bindable, _, _) => ((ScannerView)bindable).Update());

    public static readonly BindableProperty IsTorchOnProperty = BindableProperty.Create(
        nameof(IsTorchOn), typeof(bool), typeof(ScannerView), false, propertyChanged: (bindable, _, _) => ((ScannerView)bindable).Update());

    public static readonly BindableProperty ScannedCommandProperty = BindableProperty.Create(nameof(ScannedCommand), typeof(ICommand), typeof(ScannerView));

    private CameraBarcodeReaderView? _camera;

    public bool HasCamera
    {
        get => (bool)GetValue(HasCameraProperty);
        set => SetValue(HasCameraProperty, value);
    }

    public bool IsScanning
    {
        get => (bool)GetValue(IsScanningProperty);
        set => SetValue(IsScanningProperty, value);
    }

    public bool IsTorchOn
    {
        get => (bool)GetValue(IsTorchOnProperty);
        set => SetValue(IsTorchOnProperty, value);
    }

    /// <summary>Gets a <see cref="ScannedCode"/> for every reading, on the main thread.</summary>
    public ICommand? ScannedCommand
    {
        get => (ICommand?)GetValue(ScannedCommandProperty);
        set => SetValue(ScannedCommandProperty, value);
    }

    private void Update()
    {
        if (!HasCamera)
        {
            return;
        }

        if (_camera is null)
        {
            _camera = new CameraBarcodeReaderView { Options = LabelPictureReader.Options, CameraLocation = CameraLocation.Rear };
            _camera.BarcodesDetected += OnDetected;
            Content = _camera;
        }

        _camera.IsDetecting = IsScanning;
        _camera.IsTorchOn = IsTorchOn;
    }

    // The library raises this on the thread that looks at the camera's pictures.
    private void OnDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (e.Results is { Length: > 0 } results && !string.IsNullOrEmpty(results[0].Value))
        {
            var code = new ScannedCode(results[0].Value, results[0].Format.ToString());
            Dispatcher.Dispatch(() =>
            {
                if (ScannedCommand?.CanExecute(code) == true)
                {
                    ScannedCommand.Execute(code);
                }
            });
        }
    }
}
