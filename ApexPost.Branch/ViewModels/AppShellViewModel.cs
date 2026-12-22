using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;

namespace ApexPost.Branch.ViewModels;

/// <summary>The flyout header: who is signed in.</summary>
public sealed class AppShellViewModel(StaffSession session) : ObservableObject
{
    public string DisplayName => session.DisplayName;

    public string Email => session.Email;

    public string Role => session.Role;

    public string Initials => string.Concat(session.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(word => word[0])).ToUpperInvariant();
}
