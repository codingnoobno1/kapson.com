using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

public sealed record EnterpriseTokenGrant(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    string TokenType,
    bool MustChangePassword,
    string DisplayName,
    string? TenantKey,
    string Portal,
    string? AllowedStores,
    string? AllowedBrands,
    IReadOnlyList<string> Permissions);

public enum EnterpriseTokenFailure
{
    None,
    InvalidCredentials,
    LockedOut,
    Disabled,
    NotAllowedPortal,
    InvalidRefreshToken,
    MobileAccessNotGranted,
    TenantMobileApiDisabled
}

public sealed record EnterpriseTokenResult(EnterpriseTokenGrant? Grant, EnterpriseTokenFailure Failure)
{
    public bool Succeeded => Grant is not null;
    public static EnterpriseTokenResult Ok(EnterpriseTokenGrant grant) => new(grant, EnterpriseTokenFailure.None);
    public static EnterpriseTokenResult Fail(EnterpriseTokenFailure failure) => new(null, failure);
}

public interface IEnterpriseTokenService
{
    Task<EnterpriseTokenResult> IssueAsync(string userName, string password, string? deviceId, string? appHead, string? appVersion, CancellationToken ct = default);
    Task<EnterpriseTokenResult> RefreshAsync(string refreshToken, string? deviceId, CancellationToken ct = default);
    Task RevokeAsync(string refreshToken, bool revokeFamily, CancellationToken ct = default);
}

/// <summary>
/// Copied &amp; enhanced from Vispl.HRManagement.Identity.Admin.MobileTokenService.
/// Enforces BOTH DB-level Tenant Mobile API switches (TenantChannelPolicies) AND user-level
/// MobileAccessEnabled + device registration + refresh-token family replay protection.
/// </summary>
public sealed class EnterpriseTokenService(
    UserManager<EnterpriseUser> userManager,
    SignInManager<EnterpriseUser> signInManager,
    EnterpriseIdentityDbContext dbContext,
    EnterpriseSigningKeyProvider keyProvider,
    IOptions<EnterpriseTokenOptions> options,
    ILogger<EnterpriseTokenService> logger) : IEnterpriseTokenService
{
    private readonly EnterpriseTokenOptions settings = options.Value;

    public async Task<EnterpriseTokenResult> IssueAsync(
        string userName, string password, string? deviceId, string? appHead, string? appVersion, CancellationToken ct = default)
    {
        var user = await userManager.FindByNameAsync(userName.Trim());
        if (user is null)
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.InvalidCredentials);

        // Platform super-admins sign in via the web /kapmanage/admin console, never mobile API tokens.
        if (user.Portal == AccountPortal.Platform)
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.NotAllowedPortal);

        if (!user.IsActive)
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.Disabled);

        var check = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (check.IsLockedOut) return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.LockedOut);
        if (!check.Succeeded) return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.InvalidCredentials);

        // DB Gate 1: Tenant-level Mobile / POS API switch
        var policy = string.IsNullOrWhiteSpace(user.TenantKey)
            ? null
            : await dbContext.TenantChannelPolicies.AsNoTracking()
                .SingleOrDefaultAsync(t => t.TenantKey == user.TenantKey, ct);

        if (policy is null || !policy.IsActive ||
            (user.Portal == AccountPortal.Pos ? !policy.PosApiEnabled : !policy.EnterpriseMobileApiEnabled))
        {
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.TenantMobileApiDisabled);
        }

        // DB Gate 2: User-level MobileAccessEnabled switch
        if (user.Portal != AccountPortal.Candidate && !user.MobileAccessEnabled)
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.MobileAccessNotGranted);

        var now = DateTimeOffset.UtcNow;
        user.PreviousLoginUtc = user.LastLoginUtc;
        user.LastLoginUtc = now;
        user.UpdatedUtc = now;
        await userManager.UpdateAsync(user);

        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            await UpsertDeviceAsync(user, deviceId.Trim(), appHead, appVersion, now, ct);
        }

        return EnterpriseTokenResult.Ok(await GrantAsync(user, Guid.NewGuid().ToString("N"), deviceId, ct));
    }

    public async Task<EnterpriseTokenResult> RefreshAsync(string refreshToken, string? deviceId, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var now = DateTimeOffset.UtcNow;
        var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null) return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.InvalidRefreshToken);

        if (stored.ConsumedUtc is not null)
        {
            await RevokeFamilyAsync(stored.FamilyId, "Replay detected", now, ct);
            logger.LogWarning("Enterprise refresh token replay detected for user {UserId}; family {FamilyId} revoked.",
                stored.UserId, stored.FamilyId);
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.InvalidRefreshToken);
        }

        if (!stored.IsActive(now))
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.InvalidRefreshToken);

        var user = await userManager.FindByIdAsync(stored.UserId);
        if (user is null || !user.IsActive)
        {
            await RevokeFamilyAsync(stored.FamilyId, "Account unavailable", now, ct);
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.Disabled);
        }

        var policy = string.IsNullOrWhiteSpace(user.TenantKey)
            ? null
            : await dbContext.TenantChannelPolicies.AsNoTracking()
                .SingleOrDefaultAsync(t => t.TenantKey == user.TenantKey, ct);

        if (policy is null || !policy.IsActive ||
            (user.Portal == AccountPortal.Pos ? !policy.PosApiEnabled : !policy.EnterpriseMobileApiEnabled))
        {
            await RevokeFamilyAsync(stored.FamilyId, "Tenant Mobile API disabled", now, ct);
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.TenantMobileApiDisabled);
        }

        if (user.Portal != AccountPortal.Candidate && !user.MobileAccessEnabled)
        {
            await RevokeFamilyAsync(stored.FamilyId, "Mobile access revoked", now, ct);
            return EnterpriseTokenResult.Fail(EnterpriseTokenFailure.MobileAccessNotGranted);
        }

        stored.ConsumedUtc = now;
        await dbContext.SaveChangesAsync(ct);

        return EnterpriseTokenResult.Ok(await GrantAsync(user, stored.FamilyId, deviceId ?? stored.DeviceId, ct));
    }

    public async Task RevokeAsync(string refreshToken, bool revokeFamily, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var now = DateTimeOffset.UtcNow;
        var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null) return;

        if (revokeFamily)
        {
            await RevokeFamilyAsync(stored.FamilyId, "Signed out", now, ct);
            return;
        }

        stored.RevokedUtc = now;
        stored.RevokedReason = "Signed out";
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task<EnterpriseTokenGrant> GrantAsync(
        EnterpriseUser user, string familyId, string? deviceId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var roleNames = await userManager.GetRolesAsync(user);
        var roleIds = await dbContext.Roles
            .Where(r => r.Name != null && roleNames.Contains(r.Name))
            .Select(r => r.Id)
            .ToListAsync(ct);

        var permissions = await dbContext.RolePermissions
            .Where(p => roleIds.Contains(p.RoleId))
            .Select(p => p.PermissionKey)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync(ct);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new("auth_zone", "enterprise"),
            new("display_name", user.DisplayName),
            new("account_portal", user.Portal.ToString()),
            new("account_active", "true"),
            new("must_change_password", user.MustChangePassword ? "true" : "false")
        };

        if (!string.IsNullOrWhiteSpace(user.TenantKey))
        {
            claims.Add(new("tenant_key", user.TenantKey));
            claims.Add(new("tenant_id", user.TenantKey));
        }
        if (!string.IsNullOrWhiteSpace(user.EmployeeNumber)) claims.Add(new("employee_number", user.EmployeeNumber));
        if (!string.IsNullOrWhiteSpace(user.AllowedCompanyCodes)) claims.Add(new("allowed_companies", user.AllowedCompanyCodes));
        if (!string.IsNullOrWhiteSpace(user.AllowedStoreCodes)) claims.Add(new("allowed_stores", user.AllowedStoreCodes));
        if (!string.IsNullOrWhiteSpace(user.AllowedBrandCodes)) claims.Add(new("allowed_brands", user.AllowedBrandCodes));
        foreach (var r in roleNames) claims.Add(new(ClaimTypes.Role, r));
        foreach (var p in permissions) claims.Add(new("permission", p));

        var credentials = new SigningCredentials(new SymmetricSecurityKey(keyProvider.Key), SecurityAlgorithms.HmacSha256);
        var expires = now.AddMinutes(settings.AccessTokenMinutes);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        var rawRefresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        dbContext.RefreshTokens.Add(new EnterpriseRefreshToken
        {
            TokenHash = Hash(rawRefresh),
            UserId = user.Id,
            TenantKey = user.TenantKey,
            FamilyId = familyId,
            DeviceId = deviceId,
            CreatedUtc = now,
            ExpiresUtc = now.AddDays(settings.RefreshTokenDays)
        });
        await dbContext.SaveChangesAsync(ct);

        return new EnterpriseTokenGrant(
            AccessToken: new JwtSecurityTokenHandler().WriteToken(token),
            RefreshToken: rawRefresh,
            ExpiresInSeconds: settings.AccessTokenMinutes * 60,
            TokenType: "Bearer",
            MustChangePassword: user.MustChangePassword,
            DisplayName: user.DisplayName,
            TenantKey: user.TenantKey,
            Portal: user.Portal.ToString(),
            AllowedStores: user.AllowedStoreCodes,
            AllowedBrands: user.AllowedBrandCodes,
            Permissions: permissions);
    }

    private async Task UpsertDeviceAsync(EnterpriseUser user, string deviceId, string? appHead, string? appVersion, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await dbContext.RegisteredDevices
            .FirstOrDefaultAsync(d => d.UserId == user.Id && d.DeviceId == deviceId, ct);
        if (existing is null)
        {
            dbContext.RegisteredDevices.Add(new RegisteredDeviceEntity
            {
                TenantKey = user.TenantKey ?? "kapson",
                UserId = user.Id,
                DeviceId = deviceId,
                AppHead = appHead,
                AppVersion = appVersion,
                IsRevoked = false,
                RegisteredUtc = now,
                LastSeenUtc = now
            });
        }
        else
        {
            existing.AppHead = appHead ?? existing.AppHead;
            existing.AppVersion = appVersion ?? existing.AppVersion;
            existing.LastSeenUtc = now;
        }
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task RevokeFamilyAsync(string familyId, string reason, DateTimeOffset now, CancellationToken ct)
    {
        var family = await dbContext.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedUtc == null)
            .ToListAsync(ct);
        foreach (var item in family)
        {
            item.RevokedUtc = now;
            item.RevokedReason = reason;
        }
        await dbContext.SaveChangesAsync(ct);
    }

    private static string Hash(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}

