using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>The flyout header: who is signed in. Nothing here changes while the Shell is open, which is as long as the session.</summary>
public sealed class AppShellViewModel(IShipmentDataService data)
{
    private readonly StaffSession _session = data.Session ?? throw new InvalidOperationException("The Shell needs a signed-in member of staff.");

    public string DisplayName => _session.DisplayName;

    public string Email => _session.Email;

    public string Role => _session.Role;

    public string Initials => string.Concat(_session.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(word => word[0])).ToUpperInvariant();
}
