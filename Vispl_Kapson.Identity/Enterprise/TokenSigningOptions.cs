using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Vispl_Kapson.Identity.Enterprise;

public sealed class EnterpriseTokenOptions
{
    public const string SectionName = "EnterpriseAuth";
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = "kapson.enterprise";
    public string Audience { get; set; } = "kapson.enterprise.api";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
    public string? SigningKey { get; set; }
}

public sealed class CustomerTokenOptions
{
    public const string SectionName = "CustomerAuth";
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = "kapson.store";
    public string Audience { get; set; } = "kapson.store.api";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 30;
    public string? SigningKey { get; set; }
}

/// <summary>
/// Separate cryptographic signing key providers so Enterprise JWTs and Customer JWTs
/// can never cross-validate even if routes are misconfigured.
/// Copied and hardened from Vispl.HRManagement MobileSigningKeyProvider.
/// </summary>
public abstract class SigningKeyProviderBase
{
    public byte[] Key { get; }
    public bool IsDevelopmentKey { get; }

    protected SigningKeyProviderBase(
        IConfiguration configuration,
        IHostEnvironment environment,
        string configPath,
        string devKeyFileName)
    {
        var configured = configuration[configPath];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            byte[] decoded;
            try
            {
                decoded = Convert.FromBase64String(configured);
            }
            catch (FormatException)
            {
                throw new InvalidOperationException($"{configPath} must be base64-encoded.");
            }

            if (decoded.Length < 32)
            {
                throw new InvalidOperationException($"{configPath} must be at least 32 bytes.");
            }

            Key = decoded;
            IsDevelopmentKey = false;
            return;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                $"{configPath} is required outside Development. Supply a base64 key of at least 32 bytes via secret store or env vars.");
        }

        var keysPath = configuration["DataProtection:KeysPath"] ?? ".data-protection-keys";
        var directory = Path.IsPathRooted(keysPath)
            ? keysPath
            : Path.Combine(environment.ContentRootPath, keysPath);
        Directory.CreateDirectory(directory);

        var keyFile = Path.Combine(directory, devKeyFileName);
        if (File.Exists(keyFile))
        {
            var existing = Convert.FromBase64String(File.ReadAllText(keyFile).Trim());
            if (existing.Length >= 32)
            {
                Key = existing;
                IsDevelopmentKey = true;
                return;
            }
        }

        var generated = RandomNumberGenerator.GetBytes(64);
        File.WriteAllText(keyFile, Convert.ToBase64String(generated));
        Key = generated;
        IsDevelopmentKey = true;
    }
}

public sealed class EnterpriseSigningKeyProvider(IConfiguration configuration, IHostEnvironment environment)
    : SigningKeyProviderBase(configuration, environment, $"{EnterpriseTokenOptions.SectionName}:SigningKey", "enterprise-signing.key");

public sealed class CustomerSigningKeyProvider(IConfiguration configuration, IHostEnvironment environment)
    : SigningKeyProviderBase(configuration, environment, $"{CustomerTokenOptions.SectionName}:SigningKey", "customer-signing.key");

