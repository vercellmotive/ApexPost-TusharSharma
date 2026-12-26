namespace ApexPost.Branch.Services;

/// <summary>A short buzz for a scan that was accepted, two longer ones for a refusal. Devices without a motor stay silent.</summary>
public sealed class ScanFeedback
{
    public void Accepted() => Buzz(80);

    public async Task RejectedAsync()
    {
        Buzz(200);
        await Task.Delay(320);
        Buzz(200);
    }

    private static void Buzz(int milliseconds)
    {
        if (Vibration.Default.IsSupported)
        {
            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(milliseconds));
        }
    }
}
