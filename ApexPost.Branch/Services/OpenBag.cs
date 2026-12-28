using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The bag that is being filled. It lives as long as the app, so leaving the bag page does not empty it.</summary>
public sealed class OpenBag(AppSettings settings)
{
    private DispatchBag? _bag;

    /// <summary>The open bag, or a new one. While nothing is in it, it takes the limit that is in Settings now.</summary>
    public DispatchBag Current
    {
        get
        {
            _bag ??= new DispatchBag(settings.BagLimit);
            _bag.UseLimit(settings.BagLimit);
            return _bag;
        }
    }

    public void Forget() => _bag = null;
}
