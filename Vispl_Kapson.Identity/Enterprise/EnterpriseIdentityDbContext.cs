using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Zone B Enterprise Auth Database (KapsonEnterpriseAuthDb).
/// Physically separated from Customer Auth DB and Domain/Storefront DBs.
/// </summary>
public sealed class EnterpriseIdentityDbContext(DbContextOptions<EnterpriseIdentityDbContext> options)
    : IdentityDbContext<EnterpriseUser, EnterpriseRole, string>(options)
{
    public DbSet<EnterpriseRolePermission> RolePermissions => Set<EnterpriseRolePermission>();
    public DbSet<EnterpriseAuditEntry> IdentityAudits => Set<EnterpriseAuditEntry>();
    public DbSet<EnterpriseRefreshToken> RefreshTokens => Set<EnterpriseRefreshToken>();
    public DbSet<TenantChannelPolicyEntity> TenantChannelPolicies => Set<TenantChannelPolicyEntity>();
    public DbSet<RegisteredDeviceEntity> RegisteredDevices => Set<RegisteredDeviceEntity>();
    public DbSet<EnterpriseOidcAuthCodeEntity> OidcAuthorizationCodes => Set<EnterpriseOidcAuthCodeEntity>();
    public DbSet<EnterpriseLifecycleInboxEntity> LifecycleInbox => Set<EnterpriseLifecycleInboxEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<EnterpriseUser>(entity =>
        {
            entity.ToTable("Users", "identity");
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.TenantKey).HasMaxLength(80);
            entity.Property(x => x.EmployeeNumber).HasMaxLength(60);
            entity.Property(x => x.AllowedCompanyCodes).HasMaxLength(300);
            entity.Property(x => x.AllowedStoreCodes).HasMaxLength(400);
            entity.Property(x => x.AllowedBrandCodes).HasMaxLength(400);
            entity.Property(x => x.AllowedFinancialYears).HasMaxLength(120);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450);
            entity.HasIndex(x => new { x.TenantKey, x.Portal });
            entity.HasIndex(x => new { x.TenantKey, x.EmployeeNumber }).HasFilter("[EmployeeNumber] IS NOT NULL");
        });

        builder.Entity<EnterpriseRole>(entity =>
        {
            entity.ToTable("Roles", "identity");
            entity.Property(x => x.TenantKey).HasMaxLength(80);
            entity.Property(x => x.RoleCode).HasMaxLength(60).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.HasIndex(x => new { x.TenantKey, x.Portal, x.RoleCode })
                .IsUnique()
                .HasFilter("[TenantKey] IS NOT NULL");
        });

        builder.Entity<EnterpriseRefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens", "identity");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => x.FamilyId);
            entity.HasIndex(x => new { x.UserId, x.ExpiresUtc });
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.TenantKey).HasMaxLength(80);
            entity.Property(x => x.FamilyId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DeviceId).HasMaxLength(200);
            entity.Property(x => x.RevokedReason).HasMaxLength(200);
        });

        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles", "identity");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims", "identity");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins", "identity");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims", "identity");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens", "identity");

        builder.Entity<EnterpriseRolePermission>(entity =>
        {
            entity.ToTable("RolePermissions", "identity");
            entity.Property(x => x.RoleId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.PermissionKey).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => new { x.RoleId, x.PermissionKey }).IsUnique();
            entity.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EnterpriseAuditEntry>(entity =>
        {
            entity.ToTable("IdentityAudit", "identity");
            entity.Property(x => x.TenantKey).HasMaxLength(80);
            entity.Property(x => x.ActorUserId).HasMaxLength(450);
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.SubjectType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.SubjectId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.DetailJson).HasMaxLength(2000);
            entity.HasIndex(x => new { x.TenantKey, x.OccurredUtc });
        });

        builder.Entity<TenantChannelPolicyEntity>(entity =>
        {
            entity.ToTable("TenantChannelPolicies", "identity");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TenantKey).IsUnique();
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PrimaryDomain).HasMaxLength(240);
            entity.Property(x => x.ManagementDomain).HasMaxLength(240);
            entity.Property(x => x.ManagementPath).HasMaxLength(80).IsRequired();
            entity.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.MinimumMobileAppVersion).HasMaxLength(40).IsRequired();
        });

        builder.Entity<RegisteredDeviceEntity>(entity =>
        {
            entity.ToTable("RegisteredDevices", "identity");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.UserId, x.DeviceId }).IsUnique();
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.DeviceId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.AppHead).HasMaxLength(60);
            entity.Property(x => x.AppVersion).HasMaxLength(40);
        });

        builder.Entity<EnterpriseOidcAuthCodeEntity>(entity =>
        {
            entity.ToTable("OidcAuthorizationCodes", "identity");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CodeHash).IsUnique();
            entity.HasIndex(x => x.ExpiresUtc);
            entity.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ClientId).HasMaxLength(120).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.TenantKey).HasMaxLength(80);
            entity.Property(x => x.RedirectUri).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Scope).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Nonce).HasMaxLength(200);
            entity.Property(x => x.CodeChallenge).HasMaxLength(200);
            entity.Property(x => x.CodeChallengeMethod).HasMaxLength(20);
        });

        builder.Entity<EnterpriseLifecycleInboxEntity>(entity =>
        {
            entity.ToTable("LifecycleInbox", "identity");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => x.ProcessedUtc);
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.IdempotencyKey).HasMaxLength(160).IsRequired();
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EmployeeNumber).HasMaxLength(60).IsRequired();
            entity.Property(x => x.AccountUserName).HasMaxLength(80);
            entity.Property(x => x.ActionTaken).HasMaxLength(200).IsRequired();
        });
    }
}

