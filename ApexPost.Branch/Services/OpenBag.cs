using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The bag that is being filled. It lives as long as the app, so leaving the bag page does not empty it.</summary>
public sealed class OpenBag(AppSettings settings)
{
    private DispatchBag? _bag;

    /// <summary>The open bag, or a new one with the limit that is in Settings now.</summary>
    public DispatchBag Current => _bag ??= new DispatchBag(settings.BagLimit);

    public void Forget() => _bag = null;
}
