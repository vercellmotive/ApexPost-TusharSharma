using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ApexPost.Admin.Api;
using ApexPost.Client;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Admin.Auth;

/// <summary>
/// Signs a staff member in through the API (POST /api/v2/auth/token) and turns the answer into the panel's cookie
/// principal. The password goes from the login form to the API once and is never stored or logged here.
/// </summary>
public sealed class AdminSignIn(IHttpClientFactory httpClients, ILogger<AdminSignIn> logger)
{
    public async Task<ApiResult<ClaimsPrincipal>> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        var client = new ApexPostClient(httpClients.CreateClient(AdminApi.ClientName));
        try
        {
            var response = await client.SignInAsync(new SignInRequest { Email = email, Password = password }, ct);
            var principal = CreatePrincipal(response);
            logger.LogInformation("Staff {StaffId} signed in to the admin panel as {Role}.", principal.FindFirstValue(AdminClaims.StaffId), string.Join(",", response.Roles));
            return ApiResult<ClaimsPrincipal>.Ok(principal);
        }
        catch (Exception exception) when (ApiErrorMapper.TryMap(exception, ct, out var problem))
        {
            logger.LogWarning("Admin sign-in refused by the API: {Status} {Kind}.", problem.Status, problem.Kind);
            return ApiResult<ClaimsPrincipal>.Fail(problem);
        }
    }

    /// <summary>The cookie properties: the cookie ends exactly when the token does.</summary>
    public static AuthenticationProperties CookieProperties(ClaimsPrincipal principal) => new()
    {
        ExpiresUtc = AdminSession.ExpiresAt(principal),
        IsPersistent = false,
        AllowRefresh = false,
    };

    internal static ClaimsPrincipal CreatePrincipal(SignInResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var claims = new List<Claim>
        {
            new(AdminClaims.StaffId, ReadSubject(response.AccessToken) ?? "unknown"),
            new(ClaimTypes.Name, response.DisplayName),
            new(AdminClaims.AccessToken, response.AccessToken),
            new(AdminClaims.ExpiresAt, response.ExpiresAtUtc.ToString("O", CultureInfo.InvariantCulture)),
        };
        claims.AddRange(response.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role));
    }

    /// <summary>
    /// The staff id (sub) from the token, for the user id in logs. The token came straight from the API over HTTPS, so
    /// the panel reads it without checking the signature: the API checks it on every call.
    /// </summary>
    internal static string? ReadSubject(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=');
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            return document.RootElement.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return null;
        }
    }
}

/// <summary>Where the login page may send the user afterwards: only to a page of this app (no open redirect).</summary>
public static class ReturnUrls
{
    public static string Safe(string? returnUrl) => IsLocal(returnUrl) ? returnUrl! : "/";

    public static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
        && !url.Contains("://", StringComparison.Ordinal)
        && url.All(character => !char.IsControl(character));
}

internal static class AdminSignOut
{
    /// <summary>
    /// POST /logout, from the form in the top bar (with an antiforgery token). It deletes the cookie, and with it the
    /// panel's copy of the token. A JWT cannot be revoked, which is why the API gives the panel short-lived tokens.
    /// </summary>
    public static void MapAdminSignOut(this WebApplication app) =>
        app.MapPost("/logout", async (HttpContext context, [FromForm] string? reason, ILoggerFactory loggers) =>
        {
            loggers.CreateLogger("ApexPost.Admin.SignOut").LogInformation("Staff {StaffId} signed out.", context.User.FindFirstValue(AdminClaims.StaffId) ?? "anonymous");
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return TypedResults.LocalRedirect(reason == "expired" ? "~/login?reason=expired" : "~/login?reason=signed-out");
        });
}
