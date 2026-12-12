using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace ApexPost.Admin.Auth;

/// <summary>The roles the API puts in an admin panel token.</summary>
public static class AdminRoles
{
    public const string Admin = "Admin";
    public const string Auditor = "Auditor";
}

/// <summary>Authorization policies. Every page needs <see cref="SignedIn"/>; changes need <see cref="CanEdit"/>.</summary>
public static class AdminPolicies
{
    public const string SignedIn = "AdminPanel";
    public const string CanEdit = "CanEdit";
}

/// <summary>Claims in the panel's cookie. The API's token is one of them, so it never reaches the browser's script.</summary>
public static class AdminClaims
{
    public const string StaffId = "sub";
    public const string AccessToken = "apexpost:access_token";
    public const string ExpiresAt = "apexpost:expires_at";
}

/// <summary>
/// The admin session is exactly as long as the API token inside it. Three places use these rules, so an expired token
/// is noticed wherever the user is: the cookie handler on every HTTP request (<see cref="RejectExpiredAsync"/>), the
/// circuit every 15 seconds (<see cref="TokenExpiryAuthenticationStateProvider"/>) and every API call (AdminApi).
/// </summary>
public static class AdminSession
{
    public static DateTimeOffset? ExpiresAt(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return DateTimeOffset.TryParse(user.FindFirst(AdminClaims.ExpiresAt)?.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expires)
            ? expires
            : null;
    }

    public static string? AccessToken(ClaimsPrincipal user) => user?.FindFirst(AdminClaims.AccessToken)?.Value;

    /// <summary>Signed in, with a token that has not expired yet.</summary>
    public static bool IsActive(ClaimsPrincipal user, DateTimeOffset now) =>
        user.Identity?.IsAuthenticated == true && AccessToken(user) is not null && ExpiresAt(user) is { } expires && expires > now;

    /// <summary>Cookie event: a cookie whose token has expired signs the user out instead of letting the request in.</summary>
    public static async Task RejectExpiredAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var clock = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
        if (context.Principal is { } principal && !IsActive(principal, clock.GetUtcNow()))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}

/// <summary>
/// For an interactive (SignalR) session the cookie is read once, when the circuit starts. This provider checks the
/// token's expiry every 15 seconds; when it has passed, the user becomes anonymous in the circuit, the protected page
/// is replaced by <c>RedirectToLogin</c>, and the login page explains that the session expired.
/// </summary>
public sealed class TokenExpiryAuthenticationStateProvider(ILoggerFactory loggerFactory, TimeProvider clock)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    /// <summary>True once a session in this circuit has been ended because its token expired.</summary>
    public bool SessionExpired { get; private set; }

    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(15);

    protected override Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(authenticationState);
        var active = AdminSession.IsActive(authenticationState.User, clock.GetUtcNow());
        SessionExpired |= !active;
        return Task.FromResult(active);
    }
}
