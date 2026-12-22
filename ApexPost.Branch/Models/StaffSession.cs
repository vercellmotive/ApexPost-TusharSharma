namespace ApexPost.Branch.Models;

/// <summary>
/// Who is signed in. The access token is not here: only the data service needs it, and it keeps it in memory. Screens
/// show these values and never decide with them what a role may do; that is the API's job.
/// </summary>
public sealed record StaffSession(string DisplayName, string Email, string Role, DateTimeOffset ExpiresAtUtc);
