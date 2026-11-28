using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Identity.Enterprise;

namespace Vispl_Kapson.Identity.Customer;

public sealed class CustomerUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TenantKey { get; set; } = "kapson";
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? PreferredStoreCode { get; set; }
    public string LoyaltyTier { get; set; } = "Silver";
    public int LoyaltyPoints { get; set; } = 250;
    public bool MarketingConsent { get; set; }
    public bool IsActive { get; set; } = true;
    public int FailedAccessCount { get; set; }
    public DateTimeOffset? LockoutEndUtc { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public DateTimeOffset? LastLoginUtc { get; set; }
}

public sealed class CustomerRefreshToken
{
    public long Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public string FamilyId { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }
    public DateTimeOffset? ConsumedUtc { get; set; }
    public DateTimeOffset? RevokedUtc { get; set; }
}

/// <summary>
/// Zone A Customer Auth Database (KapsonCustomerAuthDb).
/// Physically separate database from Enterprise Auth &amp; ERP/HRMS — scales independently
/// to millions of retail shoppers.
/// </summary>
public sealed class CustomerIdentityDbContext(DbContextOptions<CustomerIdentityDbContext> options) : DbContext(options)
{
    public DbSet<CustomerUser> Customers => Set<CustomerUser>();
    public DbSet<CustomerRefreshToken> CustomerRefreshTokens => Set<CustomerRefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<CustomerUser>(entity =>
        {
            entity.ToTable("CustomerUsers", "customer_auth");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.NormalizedEmail }).IsUnique();
            entity.HasIndex(x => new { x.TenantKey, x.PhoneNumber }).IsUnique();
            entity.Property(x => x.Id).HasMaxLength(64);
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(x => x.PreferredStoreCode).HasMaxLength(30);
            entity.Property(x => x.LoyaltyTier).HasMaxLength(40).IsRequired();
        });

        builder.Entity<CustomerRefreshToken>(entity =>
        {
            entity.ToTable("CustomerRefreshTokens", "customer_auth");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.CustomerId, x.ExpiresUtc });
            entity.Property(x => x.CustomerId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.FamilyId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DeviceId).HasMaxLength(200);
        });
    }
}

public interface ICustomerAuthService
{
    Task<(CustomerProfileDto? Profile, string? Error)> RegisterAsync(RegisterCustomerRequest request, CancellationToken ct = default);
    Task<(CustomerUser? User, string? Error)> ValidateCredentialsAsync(string identifier, string password, CancellationToken ct = default);
    Task<CustomerTokenGrant> IssueTokenAsync(CustomerUser user, string? deviceId, CancellationToken ct = default);
    Task<CustomerProfileDto?> GetProfileAsync(string customerId, CancellationToken ct = default);
    Task UpdatePreferredStoreAsync(string customerId, string storeCode, CancellationToken ct = default);
    Task<int> GetCustomerCountAsync(CancellationToken ct = default);
}

public sealed class CustomerAuthService(
    CustomerIdentityDbContext dbContext,
    CustomerSigningKeyProvider signingKey,
    IOptions<CustomerTokenOptions> options) : ICustomerAuthService
{
    private readonly PasswordHasher<CustomerUser> hasher = new();
    private readonly CustomerTokenOptions settings = options.Value;

    public async Task<(CustomerProfileDto? Profile, string? Error)> RegisterAsync(RegisterCustomerRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var phone = NormalizePhone(request.PhoneNumber);

        if (await dbContext.Customers.AnyAsync(c => c.TenantKey == "kapson" && c.NormalizedEmail == normalizedEmail, ct))
            return (null, "An account with this email already exists.");

        if (await dbContext.Customers.AnyAsync(c => c.TenantKey == "kapson" && c.PhoneNumber == phone, ct))
            return (null, "An account with this phone number already exists.");

        var now = DateTimeOffset.UtcNow;
        var user = new CustomerUser
        {
            TenantKey = "kapson",
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            PhoneNumber = phone,
            PreferredStoreCode = request.PreferredStoreCode,
            MarketingConsent = request.MarketingConsent,
            LoyaltyTier = "Silver",
            LoyaltyPoints = 250,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        dbContext.Customers.Add(user);
        await dbContext.SaveChangesAsync(ct);
        return (ToProfile(user), null);
    }

    public async Task<(CustomerUser? User, string? Error)> ValidateCredentialsAsync(string identifier, string password, CancellationToken ct = default)
    {
        var trimmed = identifier.Trim();
        var normalizedEmail = trimmed.ToUpperInvariant();
        var phone = NormalizePhone(trimmed);

        var user = await dbContext.Customers.FirstOrDefaultAsync(
            c => c.TenantKey == "kapson" && (c.NormalizedEmail == normalizedEmail || c.PhoneNumber == phone), ct);

        if (user is null || !user.IsActive)
            return (null, "Invalid email/phone or password.");

        var now = DateTimeOffset.UtcNow;
        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc > now)
            return (null, "This shopper account is temporarily locked. Try again later.");

        var verification = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.FailedAccessCount++;
            if (user.FailedAccessCount >= 5)
            {
                user.LockoutEndUtc = now.AddMinutes(15);
            }
            user.UpdatedUtc = now;
            await dbContext.SaveChangesAsync(ct);
            return (null, "Invalid email/phone or password.");
        }

        user.FailedAccessCount = 0;
        user.LockoutEndUtc = null;
        user.LastLoginUtc = now;
        user.UpdatedUtc = now;
        await dbContext.SaveChangesAsync(ct);
        return (user, null);
    }

    public async Task<CustomerTokenGrant> IssueTokenAsync(CustomerUser user, string? deviceId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email),
            new("auth_zone", "customer"),
            new("display_name", user.FullName),
            new("loyalty_tier", user.LoyaltyTier),
            new("tenant_key", user.TenantKey)
        };

        if (!string.IsNullOrWhiteSpace(user.PreferredStoreCode))
            claims.Add(new("preferred_store", user.PreferredStoreCode));

        var credentials = new SigningCredentials(new SymmetricSecurityKey(signingKey.Key), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(settings.AccessTokenMinutes).UtcDateTime,
            signingCredentials: credentials);

        var rawRefresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        dbContext.CustomerRefreshTokens.Add(new CustomerRefreshToken
        {
            CustomerId = user.Id,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawRefresh))),
            FamilyId = Guid.NewGuid().ToString("N"),
            DeviceId = deviceId,
            CreatedUtc = now,
            ExpiresUtc = now.AddDays(settings.RefreshTokenDays)
        });
        await dbContext.SaveChangesAsync(ct);

        return new CustomerTokenGrant(
            AccessToken: new JwtSecurityTokenHandler().WriteToken(token),
            RefreshToken: rawRefresh,
            ExpiresInSeconds: settings.AccessTokenMinutes * 60,
            TokenType: "Bearer",
            Profile: ToProfile(user));
    }

    public async Task<CustomerProfileDto?> GetProfileAsync(string customerId, CancellationToken ct = default)
    {
        var user = await dbContext.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, ct);
        return user is null ? null : ToProfile(user);
    }

    public async Task UpdatePreferredStoreAsync(string customerId, string storeCode, CancellationToken ct = default)
    {
        var user = await dbContext.Customers.SingleOrDefaultAsync(c => c.Id == customerId, ct);
        if (user is null) return;
        user.PreferredStoreCode = storeCode.Trim();
        user.UpdatedUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(ct);
    }

    public Task<int> GetCustomerCountAsync(CancellationToken ct = default) =>
        dbContext.Customers.CountAsync(ct);

    private static string NormalizePhone(string raw) =>
        new(raw.Where(c => char.IsDigit(c) || c == '+').ToArray());

    private static CustomerProfileDto ToProfile(CustomerUser u) => new(
        u.Id, u.FullName, u.Email, u.PhoneNumber, u.PreferredStoreCode,
        u.LoyaltyTier, u.LoyaltyPoints, u.IsActive, u.CreatedUtc, u.LastLoginUtc);
}

public sealed class CustomerIdentityInitializer(
    CustomerIdentityDbContext dbContext,
    ICustomerAuthService authService,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<CustomerIdentityInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Initializing Customer Auth DB (KapsonCustomerAuthDb).");
        await dbContext.Database.EnsureCreatedAsync(ct);

        var seedDemo = environment.IsDevelopment() || configuration.GetValue("Seed:DemoAccounts", false);
        if (seedDemo && !await dbContext.Customers.AnyAsync(ct))
        {
            await authService.RegisterAsync(new RegisterCustomerRequest
            {
                FullName = "Aarav Mehta",
                Email = "shopper@kapson.com",
                PhoneNumber = "+919876500101",
                Password = "Shopper@2026!",
                PreferredStoreCode = "STR-CHD-01",
                MarketingConsent = true
            }, ct);
        }
    }
}

