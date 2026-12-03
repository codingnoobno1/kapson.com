namespace Vispl_Kapson.BM.ITF;

public sealed record UserThemePreferenceDto(
    string ThemeKey,
    string? CustomPrimaryHex,
    DateTimeOffset UpdatedUtc);

public interface IUserThemePreferenceManager
{
    Task<UserThemePreferenceDto?> GetAsync(
        string tenantKey,
        string userKey,
        CancellationToken ct = default);

    Task<UserThemePreferenceDto> SaveAsync(
        string tenantKey,
        string userKey,
        string themeKey,
        string? customPrimaryHex = null,
        CancellationToken ct = default);
}
