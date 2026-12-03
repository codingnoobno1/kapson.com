using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class UserThemePreferenceRepository(ErpDbContext db) : IUserThemePreferenceRepository
{
    public async Task<ErpUserThemePreferenceRecord?> GetAsync(
        string tenantKey,
        string userKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tenantKey) || string.IsNullOrWhiteSpace(userKey))
            return null;

        var t = tenantKey.Trim();
        var u = userKey.Trim();

        var entity = await db.UserThemePreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantKey == t && x.UserKey == u, ct);

        return entity is null
            ? null
            : new ErpUserThemePreferenceRecord(
                entity.TenantKey,
                entity.UserKey,
                entity.ThemeKey,
                entity.CustomPrimaryHex,
                entity.UpdatedUtc);
    }

    public async Task<ErpUserThemePreferenceRecord> SaveAsync(
        string tenantKey,
        string userKey,
        string themeKey,
        string? customPrimaryHex,
        CancellationToken ct = default)
    {
        var t = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim();
        var u = userKey.Trim();
        var tk = string.IsNullOrWhiteSpace(themeKey) ? "kapson-navy" : themeKey.Trim();
        var hex = string.IsNullOrWhiteSpace(customPrimaryHex) ? null : customPrimaryHex.Trim();
        var now = DateTimeOffset.UtcNow;

        var entity = await db.UserThemePreferences
            .FirstOrDefaultAsync(x => x.TenantKey == t && x.UserKey == u, ct);

        if (entity is null)
        {
            entity = new ErpUserThemePreferenceEntity
            {
                TenantKey = t,
                UserKey = u,
                ThemeKey = tk,
                CustomPrimaryHex = hex,
                UpdatedUtc = now
            };
            db.UserThemePreferences.Add(entity);
        }
        else
        {
            entity.ThemeKey = tk;
            entity.CustomPrimaryHex = hex;
            entity.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(ct);

        return new ErpUserThemePreferenceRecord(
            entity.TenantKey,
            entity.UserKey,
            entity.ThemeKey,
            entity.CustomPrimaryHex,
            entity.UpdatedUtc);
    }
}
