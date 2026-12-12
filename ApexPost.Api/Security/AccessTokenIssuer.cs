using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Security;

/// <summary>A signed access token and when it stops working.</summary>
/// <param name="AccessToken">The signed JWT.</param>
/// <param name="ExpiresAtUtc">The token's exp claim.</param>
public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Signs access tokens with the key the bearer handler validates with. Staff sign-in (Week 6) and /dev/token use it, so
/// both make tokens the same way. Tokens hold an id and roles only: no name, email or other personal data.
/// </summary>
public sealed class AccessTokenIssuer(IOptions<JwtOptions> options)
{
    /// <summary>Signs a token for <paramref name="subject"/> with these roles, valid for <paramref name="lifetime"/>.</summary>
    /// <param name="subject">The sub claim: a staff id or courier id, never a name or email.</param>
    /// <param name="roles">The role claims.</param>
    /// <param name="courierId">The courierId claim, for a Courier token.</param>
    /// <param name="lifetime">How long the token is valid from now.</param>
    public IssuedToken Issue(string subject, IEnumerable<string> roles, string? courierId, TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        var jwt = options.Value;

        // The real clock, because the bearer handler checks the lifetime against the real clock too.
        var now = DateTimeOffset.UtcNow;
        var expires = now.Add(lifetime);
        var claims = new List<Claim> { new("sub", subject) };
        claims.AddRange(roles.Distinct(StringComparer.Ordinal).Select(role => new Claim(ApexPostRoles.RoleClaim, role)));
        if (!string.IsNullOrWhiteSpace(courierId))
        {
            claims.Add(new Claim(ApexPostRoles.CourierIdClaim, courierId.Trim()));
        }

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });
        return new IssuedToken(token, expires);
    }
}
