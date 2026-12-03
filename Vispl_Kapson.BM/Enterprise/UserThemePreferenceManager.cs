using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

public sealed class UserThemePreferenceManager(IUserThemePreferenceRepository repository)
    : IUserThemePreferenceManager
{
    public async Task<UserThemePreferenceDto?> GetAsync(
        string tenantKey,
        string userKey,
        CancellationToken ct = default)
    {
        var rec = await repository.GetAsync(tenantKey, userKey, ct);
        return rec is null ? null : new UserThemePreferenceDto(rec.ThemeKey, rec.CustomPrimaryHex, rec.UpdatedUtc);
    }

    public async Task<UserThemePreferenceDto> SaveAsync(
        string tenantKey,
        string userKey,
        string themeKey,
        string? customPrimaryHex = null,
        CancellationToken ct = default)
    {
        var saved = await repository.SaveAsync(tenantKey, userKey, themeKey, customPrimaryHex, ct);
        return new UserThemePreferenceDto(saved.ThemeKey, saved.CustomPrimaryHex, saved.UpdatedUtc);
    }
}
