using ApexPost.Branch.Models;

namespace ApexPost.Branch.ViewModels;

/// <summary>The flyout header: who is signed in. Nothing here changes while the Shell is open.</summary>
public sealed class AppShellViewModel(StaffSession session)
{
    public string DisplayName => session.DisplayName;

    public string Email => session.Email;

    public string Role => session.Role;

    public string Initials => string.Concat(session.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(word => word[0])).ToUpperInvariant();
}
