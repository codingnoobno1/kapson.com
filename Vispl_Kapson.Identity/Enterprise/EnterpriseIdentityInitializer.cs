using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Bootstraps KapsonEnterpriseAuthDb: creates database/schema if missing, seeds the
/// Kapson tenant channel policy, VertexAdministrator role, bootstrap Platform Admin,
/// all protected System Roles, and Development RBAC sample accounts (strictly following
/// the Scope Doc §4.4 non-name username policy).
/// </summary>
public sealed class EnterpriseIdentityInitializer(
    EnterpriseIdentityDbContext dbContext,
    UserManager<EnterpriseUser> userManager,
    RoleManager<EnterpriseRole> roleManager,
    IEnterpriseAccessRoleService roleService,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<EnterpriseIdentityInitializer> logger)
{
    public const string AdministratorRole = "VertexAdministrator";

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Initializing Enterprise Auth DB (KapsonEnterpriseAuthDb).");
        await dbContext.Database.EnsureCreatedAsync(ct);

        // Idempotent SQL upgrade for existing local/Azure Enterprise Auth databases
        if (dbContext.Database.IsSqlServer())
        {
            const string upgradeSql = """
                IF COL_LENGTH('identity.TenantChannelPolicies', 'DirectorPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [DirectorPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Dir DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'FinancePortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [FinancePortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Fin DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'SupplyChainPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [SupplyChainPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Scm DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'VmPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [VmPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Vm DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'ProjectsPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [ProjectsPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Prj DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'MarketingPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [MarketingPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Mkt DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'SecurityItPortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [SecurityItPortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Sec DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'CompliancePortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [CompliancePortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Cmp DEFAULT 1;
                IF COL_LENGTH('identity.TenantChannelPolicies', 'EmployeePortalEnabled') IS NULL
                    ALTER TABLE [identity].[TenantChannelPolicies] ADD [EmployeePortalEnabled] bit NOT NULL CONSTRAINT DF_TCP_Emp DEFAULT 1;
                IF OBJECT_ID('identity.OidcAuthorizationCodes', 'U') IS NULL
                BEGIN
                    CREATE TABLE [identity].[OidcAuthorizationCodes] (
                        [Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OidcAuthorizationCodes] PRIMARY KEY,
                        [CodeHash] nvarchar(64) NOT NULL,
                        [ClientId] nvarchar(120) NOT NULL,
                        [UserId] nvarchar(450) NOT NULL,
                        [TenantKey] nvarchar(80) NULL,
                        [RedirectUri] nvarchar(500) NOT NULL,
                        [Scope] nvarchar(300) NOT NULL,
                        [Nonce] nvarchar(200) NULL,
                        [CodeChallenge] nvarchar(200) NULL,
                        [CodeChallengeMethod] nvarchar(20) NULL,
                        [CreatedUtc] datetimeoffset NOT NULL,
                        [ExpiresUtc] datetimeoffset NOT NULL,
                        [ConsumedUtc] datetimeoffset NULL
                    );
                    CREATE UNIQUE INDEX [IX_OidcAuthorizationCodes_CodeHash] ON [identity].[OidcAuthorizationCodes] ([CodeHash]);
                    CREATE INDEX [IX_OidcAuthorizationCodes_ExpiresUtc] ON [identity].[OidcAuthorizationCodes] ([ExpiresUtc]);
                END;
                IF OBJECT_ID('identity.LifecycleInbox', 'U') IS NULL
                BEGIN
                    CREATE TABLE [identity].[LifecycleInbox] (
                        [Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_LifecycleInbox] PRIMARY KEY,
                        [TenantKey] nvarchar(80) NOT NULL,
                        [IdempotencyKey] nvarchar(160) NOT NULL,
                        [EventType] nvarchar(80) NOT NULL,
                        [EmployeeNumber] nvarchar(60) NOT NULL,
                        [AccountUserName] nvarchar(80) NULL,
                        [ActionTaken] nvarchar(200) NOT NULL,
                        [ProcessedUtc] datetimeoffset NOT NULL
                    );
                    CREATE UNIQUE INDEX [IX_LifecycleInbox_TenantKey_IdempotencyKey] ON [identity].[LifecycleInbox] ([TenantKey], [IdempotencyKey]);
                    CREATE INDEX [IX_LifecycleInbox_ProcessedUtc] ON [identity].[LifecycleInbox] ([ProcessedUtc]);
                END;
                """;
            await dbContext.Database.ExecuteSqlRawAsync(upgradeSql, ct);
        }

        var now = DateTimeOffset.UtcNow;

        // 1. Seed default Kapson tenant & DB-driven Mobile API / Portal switches
        if (!await dbContext.TenantChannelPolicies.AnyAsync(t => t.TenantKey == "kapson", ct))
        {
            dbContext.TenantChannelPolicies.Add(new TenantChannelPolicyEntity
            {
                TenantKey = "kapson",
                DisplayName = "Kapsons Retail Pvt. Ltd.",
                PrimaryDomain = "kapson.com",
                ManagementDomain = null, // Changeable later to manage.kapson.com
                ManagementPath = "/kapmanage",
                TimeZoneId = "India Standard Time",
                IsActive = true,
                StorefrontEnabled = true,
                CareersEnabled = true,
                HrPortalEnabled = true,
                ErpPortalEnabled = true,
                OperationsPortalEnabled = true,
                PosPortalEnabled = true,
                VendorPortalEnabled = true,
                AssetsPortalEnabled = true,
                CustomerMobileApiEnabled = true,
                EnterpriseMobileApiEnabled = true,
                PosApiEnabled = true,
                MinimumMobileAppVersion = "0.1.0",
                EnforceNonNameUsernames = true,
                CreatedUtc = now,
                UpdatedUtc = now
            });
            await dbContext.SaveChangesAsync(ct);
        }

        // 2. Protected Platform Administrator role
        if (!await roleManager.RoleExistsAsync(AdministratorRole))
        {
            var platformRole = new EnterpriseRole
            {
                Name = AdministratorRole,
                RoleCode = "VERTEX_ADMINISTRATOR",
                DisplayName = "Vertex Platform Administrator",
                Description = "Full control plane access across tenants, dynamic brands, RBAC and mobile API gates.",
                Portal = AccountPortal.Platform,
                IsSystem = true,
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            EnsureSucceeded(await roleManager.CreateAsync(platformRole));

            var platformPerms = EnterprisePermissionCatalog.ForPortal(AccountPortal.Platform);
            dbContext.RolePermissions.AddRange(platformPerms.Select(p => new EnterpriseRolePermission
            {
                RoleId = platformRole.Id,
                PermissionKey = p.Key,
                CreatedUtc = now
            }));
            await dbContext.SaveChangesAsync(ct);
        }

        var seedDemo = environment.IsDevelopment() || configuration.GetValue("Seed:DemoAccounts", false);

        // 3. Bootstrap Platform Admin account (opaque non-name ID by default: KPS-ADM-0001)
        var bootstrapUserName = configuration["BootstrapAdmin:UserName"] ?? "KPS-ADM-0001";
        if (await userManager.FindByNameAsync(bootstrapUserName) is null)
        {
            var password = configuration["BootstrapAdmin:Password"];
            if (string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("BootstrapAdmin:Password is required when creating the initial administrator.");

            var admin = new EnterpriseUser
            {
                UserName = bootstrapUserName,
                Email = "platform-admin@kapsons.com",
                EmailConfirmed = true,
                DisplayName = configuration["BootstrapAdmin:DisplayName"] ?? "Vertex Platform Administrator",
                TenantKey = "kapson",
                Portal = AccountPortal.Platform,
                AllowedCompanyCodes = "*",
                AllowedStoreCodes = "*",
                AllowedBrandCodes = "*",
                AllowedFinancialYears = "FY2026-27",
                IsActive = true,
                MobileAccessEnabled = false,
                MustChangePassword = !seedDemo,
                LockoutEnabled = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password));
            EnsureSucceeded(await userManager.AddToRoleAsync(admin, AdministratorRole));
            logger.LogWarning("Seeded bootstrap Platform Administrator '{UserName}'.", bootstrapUserName);
        }

        // 4. Reconcile protected System Roles for all active tenants
        var activeTenants = await dbContext.TenantChannelPolicies.AsNoTracking()
            .Where(t => t.IsActive)
            .Select(t => t.TenantKey)
            .ToListAsync(ct);

        foreach (var tenantKey in activeTenants)
        {
            await roleService.EnsureSystemRolesAsync(tenantKey, ct);
        }

        // 5. Dev / Pilot RBAC demo accounts across portals (all non-name usernames per Scope Doc §4.4)
        if (seedDemo)
        {
            var devAccounts = new (string UserName, string DisplayName, string Email, AccountPortal Portal, string RoleCode, string Stores, string Brands, bool Mobile, string? EmployeeNumber)[]
            {
                ("KPS-ERP-0101", "Merchandise & Inventory Lead", "erp-lead@kapsons.com", AccountPortal.Erp, "ERP_ADMINISTRATOR", "*", "*", true, null),
                ("KPS-OPS-0201", "Store Operations Director", "ops-director@kapsons.com", AccountPortal.Operations, "OPS_DIRECTOR", "*", "*", true, null),
                ("KPS-POS-0301", "Chandigarh Flagship Cashier", "pos-chd01@kapsons.com", AccountPortal.Pos, "POS_STORE_MANAGER", "STR-CHD-01", "*", true, null),
                ("KPS-VND-0401", "Tommy Hilfiger Brand Desk", "partner-th@brand-b2b.com", AccountPortal.Vendor, "BRAND_PARTNER", "*", "tommy-hilfiger", false, null),
                ("KPS-AST-0501", "Facilities & Asset Lead", "assets-hq@kapsons.com", AccountPortal.AssetAdmin, "ASSET_MANAGER", "*", "*", false, null),
                ("KPS-HR-0601", "HR & Payroll Manager", "hr-lead@kapsons.com", AccountPortal.Hr, "HR_ADMINISTRATOR", "*", "*", true, "EMP-1001"),
                ("KPS-DIR-0701", "Managing Director Desk", "director@kapsons.com", AccountPortal.Director, "DIRECTOR_EXECUTIVE", "*", "*", true, null),
                ("KPS-FIN-0801", "FinSys Accounts Controller", "finance@kapsons.com", AccountPortal.Finance, "FINANCE_CONTROLLER", "*", "*", false, null),
                ("KPS-SCM-0901", "Supply Chain & Production Lead", "scm-lead@kapsons.com", AccountPortal.SupplyChain, "SCM_WAREHOUSE_LEAD", "*", "*", true, null),
                ("KPS-VM-1001", "Visual Merchandising Studio Lead", "vm-studio@kapsons.com", AccountPortal.VisualMerchandising, "VM_STUDIO_LEAD", "*", "*", true, null),
                ("KPS-PRJ-1101", "BD & New-Store Projects Lead", "projects@kapsons.com", AccountPortal.Projects, "BD_PROJECTS_MANAGER", "*", "*", true, null),
                ("KPS-MKT-1201", "CRM Loyalty & Campaigns Lead", "marketing@kapsons.com", AccountPortal.Marketing, "CRM_MARKETING_MANAGER", "*", "*", false, null),
                ("KPS-SEC-1301", "IT & In-Store Security Lead", "it-security@kapsons.com", AccountPortal.SecurityIt, "IT_SECURITY_LEAD", "*", "*", true, null),
                ("KPS-CMP-1401", "CS Compliance & Quality Lead", "compliance@kapsons.com", AccountPortal.ComplianceQuality, "CS_COMPLIANCE_LEAD", "*", "*", false, null),
                ("KPS-EMP-1501", "Elante Store Associate", "staff-elante@kapsons.com", AccountPortal.Employee, "REPORTING_MANAGER", "STR-CHD-02", "*", true, "EMP-1004")
            };

            foreach (var acc in devAccounts)
            {
                var existing = await userManager.FindByNameAsync(acc.UserName);
                if (existing is not null)
                {
                    if (!string.IsNullOrWhiteSpace(acc.EmployeeNumber) && string.IsNullOrWhiteSpace(existing.EmployeeNumber))
                    {
                        existing.EmployeeNumber = acc.EmployeeNumber;
                        existing.UpdatedUtc = now;
                        await userManager.UpdateAsync(existing);
                    }
                    continue;
                }

                var user = new EnterpriseUser
                {
                    UserName = acc.UserName,
                    Email = acc.Email,
                    EmailConfirmed = true,
                    DisplayName = acc.DisplayName,
                    TenantKey = "kapson",
                    Portal = acc.Portal,
                    EmployeeNumber = acc.EmployeeNumber,
                    AllowedCompanyCodes = "KAPSON-RETAIL",
                    AllowedStoreCodes = acc.Stores,
                    AllowedBrandCodes = acc.Brands,
                    AllowedFinancialYears = "FY2026-27",
                    IsActive = true,
                    MobileAccessEnabled = acc.Mobile,
                    MustChangePassword = false,
                    LockoutEnabled = true,
                    CreatedUtc = now,
                    UpdatedUtc = now
                };
                EnsureSucceeded(await userManager.CreateAsync(user, "Kapson@2026!"));
                var roleName = EnterpriseAccessRoleService.BuildInternalName("kapson", acc.Portal, acc.RoleCode);
                if (await roleManager.RoleExistsAsync(roleName))
                {
                    EnsureSucceeded(await userManager.AddToRoleAsync(user, roleName));
                }
            }
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

