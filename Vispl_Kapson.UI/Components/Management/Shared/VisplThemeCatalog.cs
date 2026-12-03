using System.Globalization;

namespace Vispl_Kapson.UI.Components.Management.Shared;

public sealed record VisplThemePreset(
    string Key,
    string Name,
    string Genre,
    string Tagline,
    string Primary,
    string PrimaryDark,
    string PrimaryMid,
    string PrimarySoft,
    string Accent,
    string Canvas,
    string Surface,
    string SurfaceAlt,
    string Border,
    string Ink,
    string Muted,
    bool IsDark = false);

public static class VisplThemeCatalog
{
    public const string DefaultKey = "kapson-navy";

    public static readonly string[] Genres =
    [
        "Corporate & Executive",
        "Luxury & Retail",
        "Nature & Botanical",
        "Warm & Vibrant",
        "Minimal & Pastel",
        "Dark & Noir"
    ];

    public static readonly IReadOnlyList<VisplThemePreset> Presets =
    [
        // 1. Corporate & Executive (5)
        new("kapson-navy", "Kapson Navy Classic", "Corporate & Executive", "Original VISPL FinSys navy",
            "#1c3d80", "#0f2048", "#163066", "#254ea0", "#1ea8dc",
            "#eef2f7", "#ffffff", "#f5f8fc", "#dbe3ef", "#152546", "#64748b"),

        new("classic-royal", "Classic Royal Blue", "Corporate & Executive", "Matched VISPL HRMS royal blue",
            "#3375ea", "#1d4ed8", "#245bc2", "#4a86f0", "#38bdf8",
            "#f4f7fb", "#ffffff", "#f8fafc", "#dce5f2", "#142038", "#5f6e85"),

        new("oxford-indigo", "Oxford Indigo", "Corporate & Executive", "Executive royal indigo",
            "#3730a3", "#1e1b4b", "#312e81", "#4f46e5", "#818cf8",
            "#f4f4fc", "#ffffff", "#f8f8fe", "#e0e1f2", "#1a183b", "#636285"),

        new("slate-graphite", "Slate Graphite", "Corporate & Executive", "Crisp monochrome slate",
            "#334155", "#0f172a", "#1e293b", "#475569", "#38bdf8",
            "#f1f5f9", "#ffffff", "#f8fafc", "#dce3ec", "#0f172a", "#64748b"),

        new("steel-horizon", "Steel Horizon", "Corporate & Executive", "Bright enterprise cobalt",
            "#2563eb", "#172554", "#1e40af", "#3b82f6", "#60a5fa",
            "#f2f6fc", "#ffffff", "#f7faff", "#d9e3f4", "#142038", "#5c6b82"),

        // 2. Luxury & Retail (5)
        new("kapson-burgundy", "Kapson Burgundy", "Luxury & Retail", "Signature flagship wine",
            "#7c1d3a", "#450a1e", "#5b1329", "#9b2c4d", "#f5c469",
            "#faf5f6", "#ffffff", "#fdf9fa", "#eddbe0", "#261218", "#765b64"),

        new("champagne-gold", "Champagne Gold", "Luxury & Retail", "Warm atelier gold & bronze",
            "#9a6b16", "#573a08", "#78510e", "#b88424", "#f59e0b",
            "#faf7f1", "#ffffff", "#fdfbf7", "#e9e0cf", "#261e11", "#786b55"),

        new("velvet-plum", "Velvet Plum", "Luxury & Retail", "Boutique amethyst velvet",
            "#6b21a8", "#3b0764", "#511682", "#7e22ce", "#c084fc",
            "#f8f5fc", "#ffffff", "#fcf9fe", "#e7dcf1", "#231433", "#6f5b82"),

        new("espresso-bronze", "Espresso Bronze", "Luxury & Retail", "Rich leather & roasted cocoa",
            "#6f4518", "#3b2309", "#52310f", "#8b5a24", "#e6b15c",
            "#f9f6f2", "#ffffff", "#fcf9f6", "#e8ded3", "#261a10", "#766454"),

        new("obsidian-luxe", "Obsidian Luxe", "Luxury & Retail", "Editorial black & gold",
            "#27272a", "#09090b", "#18181b", "#3f3f46", "#eab308",
            "#f4f4f6", "#ffffff", "#fafafa", "#e2e2e6", "#18181b", "#63636b"),

        // 3. Nature & Botanical (5)
        new("emerald-forest", "Emerald Forest", "Nature & Botanical", "Fresh botanical emerald",
            "#047857", "#022c22", "#064e3b", "#059669", "#34d399",
            "#f2f9f6", "#ffffff", "#f7fcfa", "#d6ebe2", "#102820", "#557268"),

        new("ocean-teal", "Ocean Teal", "Nature & Botanical", "Calm coastal teal",
            "#0f766e", "#042f2e", "#115e59", "#14b8a6", "#2dd4bf",
            "#f2f9f9", "#ffffff", "#f7fcfc", "#d6ebe9", "#112827", "#557170"),

        new("deep-pine", "Deep Pine", "Nature & Botanical", "Nordic evergreen pine",
            "#166534", "#052e16", "#14532d", "#15803d", "#4ade80",
            "#f3f8f4", "#ffffff", "#f8fcf9", "#dae8dd", "#122618", "#586f5e"),

        new("sage-botanical", "Sage Botanical", "Nature & Botanical", "Organic olive & sage",
            "#3f6212", "#1a2e05", "#304b0d", "#4d7c0f", "#a3e635",
            "#f6f9f1", "#ffffff", "#fafdf6", "#e0ead4", "#1c2610", "#657157"),

        new("lagoon-aqua", "Lagoon Aqua", "Nature & Botanical", "Clear tropical cyan",
            "#0e7490", "#083344", "#155e75", "#0891b2", "#22d3ee",
            "#f1f9fb", "#ffffff", "#f7fcfe", "#d6e9ef", "#102730", "#56707a"),

        // 4. Warm & Vibrant (5)
        new("sunset-coral", "Sunset Coral", "Warm & Vibrant", "Energetic coral vermilion",
            "#dc4c3e", "#7f1d1d", "#b8372b", "#ea5e50", "#fb923c",
            "#fbf5f4", "#ffffff", "#fef9f8", "#eedfdc", "#2a1513", "#7a5f5c"),

        new("crimson-ruby", "Crimson Ruby", "Warm & Vibrant", "Bold ruby red",
            "#b91c1c", "#450a0a", "#7f1d1d", "#dc2626", "#f87171",
            "#fbf4f4", "#ffffff", "#fef9f9", "#eddcdc", "#2b1212", "#7a5b5b"),

        new("amber-marigold", "Amber Marigold", "Warm & Vibrant", "Radiant festive marigold",
            "#b45309", "#451a03", "#78350f", "#d97706", "#fbbf24",
            "#fbf7f2", "#ffffff", "#fefbf7", "#eee4d4", "#2b1d0e", "#7b6854"),

        new("terracotta-clay", "Terracotta Clay", "Warm & Vibrant", "Artisan burnt sienna",
            "#9a3412", "#431407", "#7c2d12", "#c2410c", "#fb923c",
            "#fbf5f3", "#ffffff", "#fefaf8", "#eddfd8", "#2a1710", "#796056"),

        new("magenta-bloom", "Magenta Bloom", "Warm & Vibrant", "Vibrant fuchsia rose",
            "#be185d", "#500724", "#831843", "#db2777", "#f472b6",
            "#fbf4f7", "#ffffff", "#fef9fb", "#eddae3", "#2b121e", "#7a5b6b"),

        // 5. Minimal & Pastel (5)
        new("nordic-ice", "Nordic Ice", "Minimal & Pastel", "Airy Scandinavian azure",
            "#0284c7", "#0c4a6e", "#0369a1", "#0ea5e9", "#38bdf8",
            "#f2f8fc", "#ffffff", "#f8fcfe", "#d8e9f2", "#0f2433", "#597182"),

        new("lavender-mist", "Lavender Mist", "Minimal & Pastel", "Soft studio violet",
            "#7c3aed", "#2e1065", "#5b21b6", "#8b5cf6", "#a78bfa",
            "#f6f4fc", "#ffffff", "#faf8fe", "#e4dcf4", "#1f1536", "#6b5e85"),

        new("rose-quartz", "Rose Quartz", "Minimal & Pastel", "Refined blush rose",
            "#e11d48", "#4c0519", "#9f1239", "#f43f5e", "#fb7185",
            "#fbf4f6", "#ffffff", "#fef9fa", "#efdae0", "#2b1219", "#7b5b64"),

        new("sky-cerulean", "Sky Cerulean", "Minimal & Pastel", "Crisp daylight cerulean",
            "#0369a1", "#082f49", "#075985", "#0284c7", "#38bdf8",
            "#f3f7fa", "#ffffff", "#f8fbfe", "#dae6ef", "#112331", "#5b6f80"),

        new("warm-sand", "Warm Sand", "Minimal & Pastel", "Calm stone & travertine",
            "#57534e", "#1c1917", "#44403c", "#78716c", "#d6b370",
            "#f6f5f3", "#ffffff", "#faf9f7", "#e5e2dd", "#1c1917", "#6b6560"),

        // 6. Dark & Noir (5)
        new("carbon-dark", "Carbon Dark", "Dark & Noir", "Sleek charcoal dark mode",
            "#1e293b", "#090f1d", "#0f172a", "#334155", "#38bdf8",
            "#0b1120", "#131c31", "#1b2740", "#273552", "#f1f5f9", "#94a3b8", IsDark: true),

        new("cyber-violet", "Cyber Violet", "Dark & Noir", "Deep amethyst night mode",
            "#3b0764", "#120624", "#2e1065", "#581c87", "#c084fc",
            "#0d081a", "#160f29", "#21173b", "#312354", "#f3e8ff", "#a78bfa", IsDark: true),

        new("aurora-teal-dark", "Aurora Teal Dark", "Dark & Noir", "Northern lights deep teal",
            "#113236", "#051416", "#0a2124", "#164e54", "#2dd4bf",
            "#071517", "#0e2326", "#153237", "#1f454c", "#ecfeff", "#88b4b8", IsDark: true),

        new("crimson-noir", "Crimson Noir", "Dark & Noir", "Velvet burgundy dark mode",
            "#4c0519", "#1a0309", "#2e0610", "#6b1128", "#fb7185",
            "#12070a", "#1e0d12", "#2b131a", "#421d28", "#fff1f2", "#c4959e", IsDark: true),

        new("midnight-emerald", "Midnight Emerald", "Dark & Noir", "Deep forest night mode",
            "#064e3b", "#021f17", "#04382a", "#065f46", "#34d399",
            "#061410", "#0c211b", "#132f27", "#1e453a", "#ecfdf5", "#86b5a6", IsDark: true)
    ];

    public static VisplThemePreset Resolve(string? key, string? customPrimaryHex = null)
    {
        var baseTheme = Presets.FirstOrDefault(t =>
            string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)) ?? Presets[0];

        if (!string.IsNullOrWhiteSpace(customPrimaryHex) && TryParseHex(customPrimaryHex, out var r, out var g, out var b))
        {
            return baseTheme with
            {
                Primary = $"#{r:X2}{g:X2}{b:X2}",
                PrimaryDark = Shade(r, g, b, -0.35),
                PrimaryMid = Shade(r, g, b, -0.18),
                PrimarySoft = Shade(r, g, b, 0.14)
            };
        }

        return baseTheme;
    }

    public static Dictionary<string, object> ToJsPayload(VisplThemePreset theme, string? userKey = null, string? customPrimaryHex = null) =>
        new()
        {
            ["key"] = theme.Key,
            ["userKey"] = userKey ?? string.Empty,
            ["customPrimaryHex"] = customPrimaryHex ?? string.Empty,
            ["isDark"] = theme.IsDark,
            ["vars"] = new Dictionary<string, string>
            {
                ["--vispl-navy-950"] = theme.PrimaryDark,
                ["--vispl-navy-900"] = theme.PrimaryMid,
                ["--vispl-navy-800"] = theme.Primary,
                ["--vispl-navy-700"] = theme.PrimarySoft,
                ["--vispl-cyan"] = theme.Accent,
                ["--vispl-cyan-dark"] = theme.Primary,
                ["--vispl-canvas"] = theme.Canvas,
                ["--vispl-surface"] = theme.Surface,
                ["--vispl-surface-alt"] = theme.SurfaceAlt,
                ["--vispl-border"] = theme.Border,
                ["--vispl-border-strong"] = theme.Border,
                ["--vispl-ink"] = theme.Ink,
                ["--vispl-muted"] = theme.Muted,
                ["--vispl-blue"] = theme.Primary
            }
        };

    private static bool TryParseHex(string hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        var clean = hex.Trim().TrimStart('#');
        if (clean.Length != 6) return false;
        return byte.TryParse(clean[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)
               && byte.TryParse(clean[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)
               && byte.TryParse(clean[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b);
    }

    private static string Shade(byte r, byte g, byte b, double delta)
    {
        byte Adj(byte c) => (byte)Math.Clamp((int)Math.Round(delta < 0 ? c * (1.0 + delta) : c + (255 - c) * delta), 0, 255);
        return $"#{Adj(r):X2}{Adj(g):X2}{Adj(b):X2}";
    }
}
