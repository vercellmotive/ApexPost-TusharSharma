using System.ComponentModel.DataAnnotations;

namespace ApexPost.Api.Contracts.V2;

/// <summary>A staff member's email and password, as used for the Week 3 web app.</summary>
public sealed class SignInRequest
{
    /// <summary>The staff email address, such as alice@apexpost.com.</summary>
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string? Email { get; init; }

    /// <summary>The staff password. It is checked against the stored PBKDF2 hash and never logged or returned.</summary>
    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string? Password { get; init; }
}

/// <summary>An access token for the admin panel.</summary>
/// <param name="AccessToken">The signed JWT. Send it as "Authorization: Bearer {token}".</param>
/// <param name="TokenType">Always Bearer.</param>
/// <param name="ExpiresAtUtc">When the token stops working. Sign in again after this.</param>
/// <param name="Roles">Admin (full access) or Auditor (read only).</param>
/// <param name="DisplayName">The staff member's name, to show in the admin panel. It is not in the token.</param>
public sealed record SignInResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc, IReadOnlyList<string> Roles, string DisplayName);
