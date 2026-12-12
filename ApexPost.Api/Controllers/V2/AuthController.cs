using ApexPost.Api.Contracts.V2;
using ApexPost.Api.Hosting;
using ApexPost.Api.Security;
using ApexPost.Application.Services;
using ApexPost.Domain.Enums;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ApexPost.Api.Controllers.V2;

/// <summary>
/// Week 6: staff sign-in for the admin panel. It checks the Week 3 staff accounts (PBKDF2 password hashes) and issues a
/// short-lived access token. Administrators get the Admin role and Auditors the read-only Auditor role. Counter clerks
/// and branch managers work in the counter web app and cannot use the admin panel.
/// </summary>
[ApiController]
[ApiVersion(2.0)]
[Route("api/v{version:apiVersion}/auth")]
[Tags("Authentication")]
public sealed class AuthController(
    StaffAuthenticationService staff,
    AccessTokenIssuer tokens,
    IOptions<JwtOptions> jwt,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Sign in.</summary>
    /// <remarks>
    /// Exchanges a staff email and password for an access token. A wrong password and an unknown email get the same
    /// answer, and attempts are rate limited per caller address.
    /// </remarks>
    /// <param name="request">The staff email and password.</param>
    /// <response code="200">The access token, its expiry and the roles it carries.</response>
    /// <response code="401">The email or password is wrong, or the account is deactivated.</response>
    /// <response code="403">The account exists but its role cannot use the admin panel.</response>
    [EndpointSummary("Sign in")]
    [HttpPost("token", Name = "SignIn")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiting.SignInPolicy)]
    [Consumes("application/json")]
    [ProducesResponseType<SignInResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<ActionResult<SignInResponse>> SignIn(SignInRequest request, CancellationToken ct)
    {
        // Never log the email or the password: the email is personal data and the password a secret (OBSERVABILITY.md).
        var account = await staff.AuthenticateAsync(request.Email!, request.Password!, ct);
        if (account is null)
        {
            ApiTelemetry.SignIn("refused");
            logger.LogWarning("Staff sign-in refused: {Reason}.", "wrong email or password, or a deactivated account");
            return Problem(StatusCodes.Status401Unauthorized, "Sign-in failed", "The email or password is incorrect.");
        }

        var role = account.Role switch
        {
            StaffRole.Administrator => ApexPostRoles.Admin,
            StaffRole.Auditor => ApexPostRoles.Auditor,
            _ => null,
        };
        if (role is null)
        {
            ApiTelemetry.SignIn("forbidden");
            logger.LogWarning("Staff sign-in refused for {StaffId}: role {StaffRole} cannot use the admin panel.", account.Id, account.Role);
            return Problem(StatusCodes.Status403Forbidden, "Not an admin panel account", "Your account works in the counter web app. Only administrators and auditors can use the admin panel.");
        }

        var issued = tokens.Issue(account.Id, [role], courierId: null, TimeSpan.FromMinutes(jwt.Value.AccessTokenMinutes));
        ApiTelemetry.SignIn("succeeded");
        logger.LogInformation("Staff {StaffId} signed in as {Role}; the token expires at {ExpiresAtUtc:O}.", account.Id, role, issued.ExpiresAtUtc);
        return Ok(new SignInResponse(issued.AccessToken, "Bearer", issued.ExpiresAtUtc, [role], account.Name));
    }

    private ObjectResult Problem(int status, string title, string detail) =>
        Problem(statusCode: status, title: title, detail: detail);
}
