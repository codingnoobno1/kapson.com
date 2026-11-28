using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Manages the asymmetric RSA-2048 signing key for Zone B Enterprise OIDC / OAuth 2.0 tokens (RS256).
/// Publishes only the public JWK parameters via /.well-known/jwks.json so downstream services
/// (HRMS, future VISPL FinSys, YARP Gateway) can verify tokens locally without being able to forge them.
/// </summary>
public sealed class EnterpriseOidcKeyProvider : IDisposable
{
    private readonly RSA _rsa;

    public RsaSecurityKey SigningKey { get; }
    public RsaSecurityKey ValidationKey { get; }
    public SigningCredentials SigningCredentials { get; }
    public string KeyId { get; }
    public JsonWebKey PublicJwk { get; }

    public EnterpriseOidcKeyProvider(IConfiguration configuration, IHostEnvironment environment)
    {
        _rsa = LoadOrCreateKey(configuration, environment);

        var publicParams = _rsa.ExportParameters(includePrivateParameters: false);
        KeyId = ComputeRfc7638Thumbprint(publicParams);

        SigningKey = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256);

        var publicRsa = RSA.Create();
        publicRsa.ImportParameters(publicParams);
        ValidationKey = new RsaSecurityKey(publicRsa) { KeyId = KeyId };

        PublicJwk = new JsonWebKey
        {
            Kty = JsonWebAlgorithmsKeyTypes.RSA,
            Use = JsonWebKeyUseNames.Sig,
            Alg = SecurityAlgorithms.RsaSha256,
            Kid = KeyId,
            N = Base64UrlEncoder.Encode(publicParams.Modulus),
            E = Base64UrlEncoder.Encode(publicParams.Exponent)
        };
    }

    public object GetPublicJwkObject() => new
    {
        kty = PublicJwk.Kty,
        use = PublicJwk.Use,
        alg = PublicJwk.Alg,
        kid = PublicJwk.Kid,
        n = PublicJwk.N,
        e = PublicJwk.E
    };

    private static RSA LoadOrCreateKey(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration[$"{EnterpriseOidcOptions.SectionName}:SigningPrivateKeyPem"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var pem = configured.Contains("BEGIN", StringComparison.Ordinal)
                ? configured.Replace("\\n", "\n", StringComparison.Ordinal)
                : Encoding.UTF8.GetString(Convert.FromBase64String(configured.Trim()));
            var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            return rsa;
        }

        // Persist across container restarts inside DataProtection:KeysPath (e.g. /home/kapson-dp-keys on Azure)
        var keysPath = configuration["DataProtection:KeysPath"] ?? ".data-protection-keys";
        var directory = Path.IsPathRooted(keysPath)
            ? keysPath
            : Path.Combine(environment.ContentRootPath, keysPath);
        Directory.CreateDirectory(directory);

        var pemFile = Path.Combine(directory, "enterprise-oidc-rsa.pem");
        if (File.Exists(pemFile))
        {
            var existingPem = File.ReadAllText(pemFile);
            var existing = RSA.Create();
            existing.ImportFromPem(existingPem);
            return existing;
        }

        var generated = RSA.Create(2048);
        File.WriteAllText(pemFile, generated.ExportPkcs8PrivateKeyPem());
        return generated;
    }

    private static string ComputeRfc7638Thumbprint(RSAParameters parameters)
    {
        var e = Base64UrlEncoder.Encode(parameters.Exponent);
        var n = Base64UrlEncoder.Encode(parameters.Modulus);
        var canonical = $"{{\"e\":\"{e}\",\"kty\":\"RSA\",\"n\":\"{n}\"}}";
        return Base64UrlEncoder.Encode(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    public void Dispose() => _rsa.Dispose();
}
