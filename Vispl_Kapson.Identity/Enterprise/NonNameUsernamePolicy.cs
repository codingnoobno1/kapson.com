namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Enforces Kapsons Retail ERP Scope Document §4.4 &amp; Table 16:
/// "Usernames must never be based on a person's name."
/// </summary>
public static class NonNameUsernamePolicy
{
    public static (bool IsValid, string? ErrorMessage) Validate(string userName, string displayName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return (false, "Username is required.");
        }

        var normalizedUser = new string(userName.Trim().ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (normalizedUser.Length < 4)
        {
            return (false, "Username must be at least 4 alphanumeric characters.");
        }

        var nameParts = (displayName ?? string.Empty)
            .Split([' ', '.', '-', '_', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => new string(p.ToLowerInvariant().Where(char.IsLetter).ToArray()))
            .Where(p => p.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var part in nameParts)
        {
            if (normalizedUser.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                return (false,
                    $"Security policy (§4.4): Username '{userName}' cannot contain part of the person's name ('{part}'). " +
                    "Use an opaque code such as KPS-ERP-0102 or KPS-POS-0305.");
            }
        }

        return (true, null);
    }

    public static string SuggestCode(string portalPrefix, int sequence) =>
        $"KPS-{portalPrefix.ToUpperInvariant()}-{sequence:D4}";
}

