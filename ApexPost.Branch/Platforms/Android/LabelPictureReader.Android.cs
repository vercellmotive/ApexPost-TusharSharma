using ApexPost.Branch.Models;
using ZXing.Net.Maui;

namespace ApexPost.Branch.Services;

public sealed partial class LabelPictureReader
{
    private static async partial Task<ScannedCode?> DecodeAsync(Stream picture) =>
        await BarcodeReader.DecodeAsync(picture, Options) is { Length: > 0 } codes ? new ScannedCode(codes[0].Value, codes[0].Format.ToString()) : null;
}
