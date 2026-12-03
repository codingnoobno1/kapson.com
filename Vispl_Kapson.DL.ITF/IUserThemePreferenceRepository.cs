namespace Vispl_Kapson.DL.ITF;

public sealed record ErpUserThemePreferenceRecord(
    string TenantKey,
    string UserKey,
    string ThemeKey,
    string? CustomPrimaryHex,
    DateTimeOffset UpdatedUtc);

public interface IUserThemePreferenceRepository
{
    Task<ErpUserThemePreferenceRecord?> GetAsync(
        string tenantKey,
        string userKey,
        CancellationToken ct = default);

    Task<ErpUserThemePreferenceRecord> SaveAsync(
        string tenantKey,
        string userKey,
        string themeKey,
        string? customPrimaryHex,
        CancellationToken ct = default);
}
