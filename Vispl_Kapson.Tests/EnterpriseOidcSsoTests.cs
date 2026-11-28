using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.Identity.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class EnterpriseOidcSsoTests
{
    private sealed class TempHostEnv(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Vispl_Kapson.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void KeyProvider_Generates_And_Persists_RS256_Key_Without_Leaking_Private_Material_In_Jwks()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "kapson-oidc-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["DataProtection:KeysPath"] = tempDir })
                .Build();
            var env = new TempHostEnv(tempDir);

            string kid1;
            using (var kp1 = new EnterpriseOidcKeyProvider(cfg, env))
            {
                kid1 = kp1.KeyId;
                Assert.False(string.IsNullOrWhiteSpace(kid1));
                var jwkJson = JsonSerializer.Serialize(kp1.GetPublicJwkObject());
                Assert.Contains("\"kty\":\"RSA\"", jwkJson);
                Assert.Contains("\"alg\":\"RS256\"", jwkJson);
                Assert.Contains($"\"kid\":\"{kid1}\"", jwkJson);
                Assert.DoesNotContain("\"d\":", jwkJson);
                Assert.DoesNotContain("\"p\":", jwkJson);
                Assert.DoesNotContain("\"q\":", jwkJson);
            }

            // Second startup must reload the exact same RSA key & kid
            using var kp2 = new EnterpriseOidcKeyProvider(cfg, env);
            Assert.Equal(kid1, kp2.KeyId);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void AuthorizeValidation_Enforces_Client_RedirectAllowlist_Scope_And_Pkce_S256()
    {
        using var fixture = CreateServiceFixture();
        var svc = fixture.Service;

        // Unknown client rejected without redirect
        var badClient = svc.ValidateAuthorizeRequest("unknown", "https://evil.example/cb", "code", "openid", "abc", "S256");
        Assert.False(badClient.Succeeded);
        Assert.False(badClient.SafeToRedirectToClient);
        Assert.Equal("invalid_client", badClient.Error);

        // Unregistered redirect_uri blocked (no open redirect)
        var badRedirect = svc.ValidateAuthorizeRequest("vispl-hrms-web", "https://evil.example/cb", "code", "openid", "abc", "S256");
        Assert.False(badRedirect.Succeeded);
        Assert.False(badRedirect.SafeToRedirectToClient);

        // Missing PKCE S256 rejected
        var noPkce = svc.ValidateAuthorizeRequest("vispl-hrms-web", "http://localhost:7000/signin-oidc", "code", "openid profile", null, null);
        Assert.False(noPkce.Succeeded);
        Assert.True(noPkce.SafeToRedirectToClient);
        Assert.Equal("invalid_request", noPkce.Error);

        // Plain PKCE rejected (only S256 accepted)
        var plainPkce = svc.ValidateAuthorizeRequest("vispl-hrms-web", "http://localhost:7000/signin-oidc", "code", "openid", "plain-challenge", "plain");
        Assert.False(plainPkce.Succeeded);

        // Valid request accepted
        var ok = svc.ValidateAuthorizeRequest("vispl-hrms-web", "http://localhost:7000/signin-oidc", "code", "openid profile hr", "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", "S256");
        Assert.True(ok.Succeeded);
        Assert.NotNull(ok.Client);
    }

    [Fact]
    public async Task M2M_ServiceToken_Signs_With_RS256_And_Verifies_With_Public_Key_Only()
    {
        using var fixture = CreateServiceFixture();
        var svc = fixture.Service;
        const string issuer = "https://app-kapson-dev-um4u7q.azurewebsites.net";

        // Wrong secret rejected
        var badSecret = await svc.IssueClientCredentialsTokenAsync(issuer, "vispl-hrms-web", "wrong-secret", "hrms.identity.revoke");
        Assert.False(badSecret.Succeeded);
        Assert.Equal("invalid_client", badSecret.Error);

        // Valid client_credentials grant issues RS256 JWT
        var ok = await svc.IssueClientCredentialsTokenAsync(issuer, "vispl-hrms-web", "test-secret-12345", "hrms.identity.revoke hrms.admin.read");
        Assert.True(ok.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(ok.AccessToken));
        Assert.Null(ok.IdToken);

        var principal = svc.ValidateBearerAccessToken(ok.AccessToken!, issuer);
        Assert.NotNull(principal);
        Assert.Equal("enterprise_service", principal!.FindFirst("auth_zone")?.Value);
        Assert.Contains(principal.FindAll("scp"), c => c.Value == "hrms.identity.revoke");
        Assert.Contains(principal.FindAll("scp"), c => c.Value == "hrms.admin.read");

        // Verify raw JWT header uses RS256 + expected kid
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(ok.AccessToken!);
        Assert.Equal(SecurityAlgorithms.RsaSha256, parsed.Header.Alg);
        Assert.Equal(fixture.KeyProvider.KeyId, parsed.Header.Kid);
    }

    [Fact]
    public void Discovery_Jwks_PostLogout_And_SsoLaunchUrl_Follow_Oidc_Conventions()
    {
        using var fixture = CreateServiceFixture();
        var svc = fixture.Service;

        var discoveryJson = JsonSerializer.Serialize(svc.BuildDiscoveryDocument("https://idp.kapson.com"));
        Assert.Contains("https://idp.kapson.com/connect/authorize", discoveryJson);
        Assert.Contains("https://idp.kapson.com/connect/token", discoveryJson);
        Assert.Contains("https://idp.kapson.com/.well-known/jwks.json", discoveryJson);
        Assert.Contains("RS256", discoveryJson);
        Assert.Contains("S256", discoveryJson);

        Assert.True(svc.IsValidPostLogoutRedirectUri("http://localhost:7000/hr"));
        Assert.False(svc.IsValidPostLogoutRedirectUri("https://attacker.example/phish"));

        var routing = new PortalRoutingOptions { HrmsExternalUrl = "https://app-kapson-hrms-dev-um4u7q.azurewebsites.net/hr" };
        var ssoUrl = routing.ResolveHrmsSsoUrl("kapson", "/hr/kapson/recruitment");
        Assert.Equal(
            "https://app-kapson-hrms-dev-um4u7q.azurewebsites.net/identity/hr/sso/login?tenant=kapson&returnUrl=%2Fhr%2Fkapson%2Frecruitment",
            ssoUrl);
    }

    private sealed class ServiceFixture : IDisposable
    {
        public string TempDir { get; }
        public EnterpriseOidcKeyProvider KeyProvider { get; }
        public EnterpriseOidcService Service { get; }

        public ServiceFixture()
        {
            TempDir = Path.Combine(Path.GetTempPath(), "kapson-oidc-svc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(TempDir);
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["DataProtection:KeysPath"] = TempDir })
                .Build();
            KeyProvider = new EnterpriseOidcKeyProvider(cfg, new TempHostEnv(TempDir));

            var opts = Options.Create(new EnterpriseOidcOptions
            {
                Enabled = true,
                Clients =
                [
                    new EnterpriseOidcClientOptions
                    {
                        ClientId = "vispl-hrms-web",
                        ClientSecret = "test-secret-12345",
                        RedirectUris = ["http://localhost:7000/signin-oidc"],
                        PostLogoutRedirectUris = ["http://localhost:7000/hr"],
                        AllowedScopes = ["openid", "profile", "email", "enterprise", "hr", "hrms.identity.revoke", "hrms.admin.read"],
                        AllowedGrantTypes = ["authorization_code", "client_credentials"],
                        AllowedPortals = ["Hr", "Platform"],
                        RequirePkce = true,
                        Audience = "vispl.hr.api"
                    }
                ]
            });

            Service = new EnterpriseOidcService(
                dbContext: null!,
                userManager: null!,
                keyProvider: KeyProvider,
                options: opts,
                logger: NullLogger<EnterpriseOidcService>.Instance);
        }

        public void Dispose()
        {
            KeyProvider.Dispose();
            if (Directory.Exists(TempDir)) Directory.Delete(TempDir, true);
        }
    }

    private static ServiceFixture CreateServiceFixture() => new();
}
