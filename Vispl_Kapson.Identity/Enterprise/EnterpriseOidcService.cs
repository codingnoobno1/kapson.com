using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Identity.Shared;

namespace Vispl_Kapson.Identity.Enterprise;

public sealed record OidcAuthorizeValidationResult(
    bool Succeeded,
    EnterpriseOidcClientOptions? Client,
    string? Error,
    string? ErrorDescription,
    bool SafeToRedirectToClient);

public sealed record OidcTokenExchangeResult(
    bool Succeeded,
    string? AccessToken,
    string? IdToken,
    int ExpiresInSeconds,
    string? Scope,
    string? Error,
    string? ErrorDescription);

public interface IEnterpriseOidcService
{
    string ResolveIssuer(HttpRequest request);
    string ResolveConfiguredIssuer(string fallbackIssuer);
    object BuildDiscoveryDocument(string issuer);
    object BuildJwksDocument();

    OidcAuthorizeValidationResult ValidateAuthorizeRequest(
        string? clientId,
        string? redirectUri,
        string? responseType,
        string? scope,
        string? codeChallenge,
        string? codeChallengeMethod);

    Task<(bool Allowed, string? Error, string? Description)> CheckUserPortalEligibilityAsync(
        EnterpriseUser user,
        EnterpriseOidcClientOptions client,
        CancellationToken ct = default);

    Task<string> IssueAuthorizationCodeAsync(
        EnterpriseUser user,
        EnterpriseOidcClientOptions client,
        string redirectUri,
        string scope,
        string? nonce,
        string? codeChallenge,
        string? codeChallengeMethod,
        CancellationToken ct = default);

    Task<OidcTokenExchangeResult> ExchangeAuthorizationCodeAsync(
        string issuer,
        string? clientId,
        string? clientSecret,
        string? redirectUri,
        string? code,
        string? codeVerifier,
        CancellationToken ct = default);

    Task<OidcTokenExchangeResult> IssueClientCredentialsTokenAsync(
        string issuer,
        string? clientId,
        string? clientSecret,
        string? requestedScope,
        CancellationToken ct = default);

    string MintInternalServiceToken(string issuer, string audience, params string[] scopes);
    ClaimsPrincipal? ValidateBearerAccessToken(string bearerToken, string issuer);
    bool IsValidPostLogoutRedirectUri(string? uri);
}

public sealed class EnterpriseOidcService(
    EnterpriseIdentityDbContext dbContext,
    UserManager<EnterpriseUser> userManager,
    EnterpriseOidcKeyProvider keyProvider,
    IOptions<EnterpriseOidcOptions> options,
    ILogger<EnterpriseOidcService> logger) : IEnterpriseOidcService
{
    private readonly EnterpriseOidcOptions _options = options.Value;

    public string ResolveIssuer(HttpRequest request)
    {
        if (!string.IsNullOrWhiteSpace(_options.Issuer))
        {
            return _options.Issuer.Trim().TrimEnd('/');
        }

        return $"{request.Scheme}://{request.Host}".TrimEnd('/');
    }

    public string ResolveConfiguredIssuer(string fallbackIssuer)
    {
        if (!string.IsNullOrWhiteSpace(_options.Issuer))
        {
            return _options.Issuer.Trim().TrimEnd('/');
        }

        return fallbackIssuer.Trim().TrimEnd('/');
    }

    public object BuildDiscoveryDocument(string issuer) => new
    {
        issuer,
        authorization_endpoint = $"{issuer}/connect/authorize",
        token_endpoint = $"{issuer}/connect/token",
        userinfo_endpoint = $"{issuer}/connect/userinfo",
        end_session_endpoint = $"{issuer}/connect/logout",
        jwks_uri = $"{issuer}/.well-known/jwks.json",
        response_types_supported = new[] { "code" },
        response_modes_supported = new[] { "query" },
        grant_types_supported = new[] { "authorization_code", "client_credentials" },
        subject_types_supported = new[] { "public" },
        id_token_signing_alg_values_supported = new[] { SecurityAlgorithms.RsaSha256 },
        token_endpoint_auth_methods_supported = new[] { "client_secret_post", "client_secret_basic" },
        code_challenge_methods_supported = new[] { "S256" },
        scopes_supported = new[]
        {
            "openid", "profile", "email", "enterprise", "hr",
            "hrms.identity.revoke", "hrms.admin.read", "hrms.masters.sync", "hrms.lifecycle.write",
            "finsys.journals.write", "finsys.reconciliation.read"
        },
        claims_supported = new[]
        {
            "sub", "preferred_username", "name", "email", "auth_zone",
            "tenant_key", "tenant_id", "employee_number", "account_portal",
            "allowed_companies", "allowed_stores", "allowed_brands", "allowed_fys",
            "role", "role_code", "permission", "sec_stamp"
        }
    };

    public object BuildJwksDocument() => new
    {
        keys = new[] { keyProvider.GetPublicJwkObject() }
    };

    public OidcAuthorizeValidationResult ValidateAuthorizeRequest(
        string? clientId,
        string? redirectUri,
        string? responseType,
        string? scope,
        string? codeChallenge,
        string? codeChallengeMethod)
    {
        if (!_options.Enabled)
        {
            return new(false, null, "temporarily_unavailable", "Enterprise OIDC SSO is disabled.", false);
        }

        var client = FindClient(clientId);
        if (client is null)
        {
            return new(false, null, "invalid_client", "Unknown OIDC client_id.", false);
        }

        if (string.IsNullOrWhiteSpace(redirectUri) ||
            !client.RedirectUris.Any(u => string.Equals(u.Trim(), redirectUri.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return new(false, client, "invalid_request", "Unregistered redirect_uri.", false);
        }

        if (!client.AllowedGrantTypes.Any(g => string.Equals(g, "authorization_code", StringComparison.OrdinalIgnoreCase)))
        {
            return new(false, client, "unauthorized_client", "Client is not permitted to use authorization_code flow.", true);
        }

        if (!string.Equals(responseType?.Trim(), "code", StringComparison.Ordinal))
        {
            return new(false, client, "unsupported_response_type", "Only response_type=code is supported.", true);
        }

        var requestedScopes = SplitScopes(scope);
        if (!requestedScopes.Contains("openid", StringComparer.Ordinal))
        {
            return new(false, client, "invalid_scope", "The 'openid' scope is required.", true);
        }

        if (client.RequirePkce)
        {
            if (string.IsNullOrWhiteSpace(codeChallenge) ||
                !string.Equals(codeChallengeMethod, "S256", StringComparison.Ordinal))
            {
                return new(false, client, "invalid_request", "PKCE with code_challenge_method=S256 is required.", true);
            }
        }

        return new(true, client, null, null, true);
    }

    public async Task<(bool Allowed, string? Error, string? Description)> CheckUserPortalEligibilityAsync(
        EnterpriseUser user,
        EnterpriseOidcClientOptions client,
        CancellationToken ct = default)
    {
        if (!user.IsActive)
        {
            return (false, "access_denied", "Enterprise account is deactivated.");
        }

        if (user.MustChangePassword)
        {
            return (false, "access_denied", "Password change required before SSO sign-in.");
        }

        if (client.AllowedPortals.Count > 0 &&
            !client.AllowedPortals.Any(p => string.Equals(p, user.Portal.ToString(), StringComparison.OrdinalIgnoreCase)))
        {
            return (false, "access_denied", $"Portal '{user.Portal}' is not authorized for client '{client.ClientId}'.");
        }

        if (user.Portal != AccountPortal.Platform && !string.IsNullOrWhiteSpace(user.TenantKey))
        {
            var policy = await dbContext.TenantChannelPolicies.AsNoTracking()
                .SingleOrDefaultAsync(t => t.TenantKey == user.TenantKey, ct);
            if (policy is null || !policy.IsActive || !PlatformIdentityExtensions.IsPortalEnabled(policy, user.Portal))
            {
                return (false, "access_denied", "The requested portal is disabled for this tenant.");
            }
        }

        return (true, null, null);
    }

    public async Task<string> IssueAuthorizationCodeAsync(
        EnterpriseUser user,
        EnterpriseOidcClientOptions client,
        string redirectUri,
        string scope,
        string? nonce,
        string? codeChallenge,
        string? codeChallengeMethod,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var rawCode = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var codeHash = ComputeSha256Hex(rawCode);

        var expired = await dbContext.OidcAuthorizationCodes
            .Where(c => c.ExpiresUtc < now.AddMinutes(-5))
            .OrderBy(c => c.ExpiresUtc)
            .Take(50)
            .ToListAsync(ct);
        if (expired.Count > 0)
        {
            dbContext.OidcAuthorizationCodes.RemoveRange(expired);
        }

        dbContext.OidcAuthorizationCodes.Add(new EnterpriseOidcAuthCodeEntity
        {
            CodeHash = codeHash,
            ClientId = client.ClientId,
            UserId = user.Id,
            TenantKey = user.TenantKey,
            RedirectUri = redirectUri.Trim(),
            Scope = NormalizeAllowedScopes(scope, client.AllowedScopes),
            Nonce = nonce,
            CodeChallenge = codeChallenge,
            CodeChallengeMethod = codeChallengeMethod,
            CreatedUtc = now,
            ExpiresUtc = now.AddSeconds(Math.Clamp(_options.AuthorizationCodeSeconds, 15, 300))
        });

        await dbContext.SaveChangesAsync(ct);
        logger.LogInformation("Issued OIDC authorization code for user {UserName} ({Portal}) to client {ClientId}.",
            user.UserName, user.Portal, client.ClientId);
        return rawCode;
    }

    public async Task<OidcTokenExchangeResult> ExchangeAuthorizationCodeAsync(
        string issuer,
        string? clientId,
        string? clientSecret,
        string? redirectUri,
        string? code,
        string? codeVerifier,
        CancellationToken ct = default)
    {
        var client = FindClient(clientId);
        if (client is null || !VerifyClientSecret(client, clientSecret))
        {
            return new(false, null, null, 0, null, "invalid_client", "Client authentication failed.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return new(false, null, null, 0, null, "invalid_grant", "Authorization code is required.");
        }

        var now = DateTimeOffset.UtcNow;
        var codeHash = ComputeSha256Hex(code.Trim());
        var stored = await dbContext.OidcAuthorizationCodes
            .SingleOrDefaultAsync(c => c.CodeHash == codeHash, ct);

        if (stored is null || !string.Equals(stored.ClientId, client.ClientId, StringComparison.Ordinal))
        {
            return new(false, null, null, 0, null, "invalid_grant", "Authorization code is invalid.");
        }

        if (!stored.IsUsable(now))
        {
            logger.LogWarning("Rejected expired or replayed OIDC authorization code for client {ClientId}.", client.ClientId);
            return new(false, null, null, 0, null, "invalid_grant", "Authorization code is expired or already consumed.");
        }

        if (!string.Equals(stored.RedirectUri, redirectUri?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return new(false, null, null, 0, null, "invalid_grant", "redirect_uri mismatch.");
        }

        if (!string.IsNullOrWhiteSpace(stored.CodeChallenge))
        {
            if (string.IsNullOrWhiteSpace(codeVerifier) || !VerifyPkceS256(codeVerifier, stored.CodeChallenge))
            {
                return new(false, null, null, 0, null, "invalid_grant", "PKCE code_verifier validation failed.");
            }
        }

        stored.ConsumedUtc = now;
        await dbContext.SaveChangesAsync(ct);

        var user = await userManager.FindByIdAsync(stored.UserId);
        if (user is null)
        {
            return new(false, null, null, 0, null, "invalid_grant", "User no longer exists.");
        }

        var (allowed, err, desc) = await CheckUserPortalEligibilityAsync(user, client, ct);
        if (!allowed)
        {
            return new(false, null, null, 0, null, err ?? "access_denied", desc ?? "Account is no longer eligible.");
        }

        var claims = await BuildEnterpriseClaimsAsync(user, stored.Nonce, ct);
        var handler = new JwtSecurityTokenHandler();

        var idToken = handler.WriteToken(new JwtSecurityToken(
            issuer: issuer,
            audience: client.ClientId,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(Math.Clamp(_options.IdTokenMinutes, 5, 60)).UtcDateTime,
            signingCredentials: keyProvider.SigningCredentials));

        var accessClaims = claims
            .Where(c => c.Type != JwtRegisteredClaimNames.Nonce)
            .Append(new Claim("scope", stored.Scope))
            .ToList();

        var accessMinutes = Math.Clamp(_options.AccessTokenMinutes, 5, 60);
        var accessToken = handler.WriteToken(new JwtSecurityToken(
            issuer: issuer,
            audience: string.IsNullOrWhiteSpace(client.Audience) ? "kapson.enterprise.api" : client.Audience,
            claims: accessClaims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(accessMinutes).UtcDateTime,
            signingCredentials: keyProvider.SigningCredentials));

        return new(true, accessToken, idToken, accessMinutes * 60, stored.Scope, null, null);
    }

    public Task<OidcTokenExchangeResult> IssueClientCredentialsTokenAsync(
        string issuer,
        string? clientId,
        string? clientSecret,
        string? requestedScope,
        CancellationToken ct = default)
    {
        var client = FindClient(clientId);
        if (client is null || !VerifyClientSecret(client, clientSecret))
        {
            return Task.FromResult(new OidcTokenExchangeResult(false, null, null, 0, null, "invalid_client", "Client authentication failed."));
        }

        if (!client.AllowedGrantTypes.Any(g => string.Equals(g, "client_credentials", StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new OidcTokenExchangeResult(false, null, null, 0, null, "unauthorized_client", "client_credentials grant not enabled."));
        }

        var requestedScopes = SplitScopes(requestedScope);
        List<string> scopes;
        if (requestedScopes.Count == 0)
        {
            scopes = client.AllowedScopes.ToList();
        }
        else
        {
            scopes = requestedScopes.Where(s => client.AllowedScopes.Contains(s, StringComparer.OrdinalIgnoreCase)).ToList();
            if (scopes.Count == 0)
            {
                return Task.FromResult(new OidcTokenExchangeResult(false, null, null, 0, null, "invalid_scope", "Requested scope is not permitted for this client."));
            }
        }

        var grantedScope = string.Join(' ', scopes);
        var token = MintInternalServiceToken(
            issuer,
            string.IsNullOrWhiteSpace(client.Audience) ? "vispl.hr.api" : client.Audience,
            scopes.ToArray());

        return Task.FromResult(new OidcTokenExchangeResult(true, token, null, 300, grantedScope, null, null));
    }

    public string MintInternalServiceToken(string issuer, string audience, params string[] scopes)
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "service:kapson-enterprise-idp"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("auth_zone", "enterprise_service"),
            new("scope", string.Join(' ', scopes))
        };

        foreach (var s in scopes)
        {
            claims.Add(new Claim("scp", s));
        }

        var jwt = new JwtSecurityToken(
            issuer: issuer.TrimEnd('/'),
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(5).UtcDateTime,
            signingCredentials: keyProvider.SigningCredentials);

        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    public ClaimsPrincipal? ValidateBearerAccessToken(string bearerToken, string issuer)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer.TrimEnd('/'),
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = keyProvider.ValidationKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            return handler.ValidateToken(bearerToken, parameters, out _);
        }
        catch
        {
            return null;
        }
    }

    public bool IsValidPostLogoutRedirectUri(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri)) return false;
        return _options.Clients.Any(c =>
            c.PostLogoutRedirectUris.Any(u => string.Equals(u.Trim(), uri.Trim(), StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<List<Claim>> BuildEnterpriseClaimsAsync(
        EnterpriseUser user,
        string? nonce,
        CancellationToken ct)
    {
        var roleNames = await userManager.GetRolesAsync(user);
        var roles = await dbContext.Roles.AsNoTracking()
            .Where(r => r.Name != null && roleNames.Contains(r.Name))
            .Select(r => new { r.Id, r.Name, r.RoleCode })
            .ToListAsync(ct);

        var roleIds = roles.Select(r => r.Id).ToList();
        var permissions = await dbContext.RolePermissions.AsNoTracking()
            .Where(p => roleIds.Contains(p.RoleId))
            .Select(p => p.PermissionKey)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync(ct);

        var iatUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, iatUnix, ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.AuthTime, iatUnix, ClaimValueTypes.Integer64),
            new("preferred_username", user.UserName ?? string.Empty),
            new("name", user.DisplayName),
            new("display_name", user.DisplayName),
            new("email", user.Email ?? string.Empty),
            new("auth_zone", "enterprise"),
            new("account_portal", user.Portal.ToString()),
            new("account_active", user.IsActive ? "true" : "false"),
            new("must_change_password", user.MustChangePassword ? "true" : "false"),
            new("sec_stamp", user.SecurityStamp ?? string.Empty)
        };

        if (!string.IsNullOrWhiteSpace(nonce))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Nonce, nonce));
        }

        if (!string.IsNullOrWhiteSpace(user.TenantKey))
        {
            claims.Add(new Claim("tenant_key", user.TenantKey));
            claims.Add(new Claim("tenant_id", user.TenantKey));
        }

        if (!string.IsNullOrWhiteSpace(user.EmployeeNumber))
        {
            claims.Add(new Claim("employee_number", user.EmployeeNumber));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedCompanyCodes))
        {
            claims.Add(new Claim("allowed_companies", user.AllowedCompanyCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedStoreCodes))
        {
            claims.Add(new Claim("allowed_stores", user.AllowedStoreCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedBrandCodes))
        {
            claims.Add(new Claim("allowed_brands", user.AllowedBrandCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedFinancialYears))
        {
            claims.Add(new Claim("allowed_fys", user.AllowedFinancialYears));
        }

        foreach (var role in roles)
        {
            if (!string.IsNullOrWhiteSpace(role.Name))
            {
                claims.Add(new Claim("role", role.Name));
            }
            if (!string.IsNullOrWhiteSpace(role.RoleCode))
            {
                claims.Add(new Claim("role_code", role.RoleCode));
            }
        }

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        return claims;
    }

    private EnterpriseOidcClientOptions? FindClient(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId)) return null;
        return _options.Clients.FirstOrDefault(c =>
            string.Equals(c.ClientId, clientId.Trim(), StringComparison.Ordinal));
    }

    private static bool VerifyClientSecret(EnterpriseOidcClientOptions client, string? supplied)
    {
        if (string.IsNullOrWhiteSpace(client.ClientSecret)) return false;
        if (string.IsNullOrWhiteSpace(supplied)) return false;

        var expectedBytes = Encoding.UTF8.GetBytes(client.ClientSecret);
        var actualBytes = Encoding.UTF8.GetBytes(supplied);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private static bool VerifyPkceS256(string verifier, string expectedChallenge)
    {
        var computed = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var a = Encoding.ASCII.GetBytes(computed);
        var b = Encoding.ASCII.GetBytes(expectedChallenge);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    private static string ComputeSha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static List<string> SplitScopes(string? scope) =>
        string.IsNullOrWhiteSpace(scope)
            ? []
            : scope.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToList();

    private static string NormalizeAllowedScopes(string? requestedScope, List<string> allowed)
    {
        var req = SplitScopes(requestedScope);
        if (req.Count == 0)
        {
            return string.Join(' ', allowed);
        }

        var filtered = req.Where(s => allowed.Contains(s, StringComparer.OrdinalIgnoreCase)).ToList();
        return string.Join(' ', filtered.Count > 0 ? filtered : allowed);
    }
}
