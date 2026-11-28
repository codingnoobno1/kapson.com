using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.Identity.Customer;
using Vispl_Kapson.Identity.Enterprise;

namespace Vispl_Kapson.Identity.Shared;

public static class PlatformAuthSchemes
{
    public const string EnterpriseCookie = "Identity.Application";
    public const string CustomerCookie = "Kapson.Customer.Cookie";
    public const string EnterpriseBearer = "EnterpriseBearer";
    public const string CustomerBearer = "CustomerBearer";
}

public static class PlatformPolicies
{
    public const string EnterpriseAuthenticated = "EnterpriseAuthenticated";
    public const string EnterpriseActive = "EnterpriseActive";
    public const string PlatformAdmin = "PlatformAdmin";
    public const string DirectorPortal = "DirectorPortal";
    public const string ErpPortal = "ErpPortal";
    public const string FinancePortal = "FinancePortal";
    public const string SupplyChainPortal = "SupplyChainPortal";
    public const string OperationsPortal = "OperationsPortal";
    public const string VmPortal = "VmPortal";
    public const string ProjectsPortal = "ProjectsPortal";
    public const string PosPortal = "PosPortal";
    public const string MarketingPortal = "MarketingPortal";
    public const string VendorPortal = "VendorPortal";
    public const string AssetPortal = "AssetPortal";
    public const string SecurityItPortal = "SecurityItPortal";
    public const string CompliancePortal = "CompliancePortal";
    public const string HrPortal = "HrPortal";
    public const string EmployeePortal = "EmployeePortal";
    public const string CustomerAuthenticated = "CustomerAuthenticated";
}

public static class PlatformIdentityExtensions
{
    public static IServiceCollection AddPlatformIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var enterpriseAuthConn = configuration.GetConnectionString("EnterpriseAuth")
            ?? throw new InvalidOperationException("ConnectionStrings:EnterpriseAuth is required.");
        var customerAuthConn = configuration.GetConnectionString("CustomerAuth")
            ?? throw new InvalidOperationException("ConnectionStrings:CustomerAuth is required.");

        services.Configure<EnterpriseTokenOptions>(configuration.GetSection(EnterpriseTokenOptions.SectionName));
        services.Configure<CustomerTokenOptions>(configuration.GetSection(CustomerTokenOptions.SectionName));
        services.Configure<PortalRoutingOptions>(configuration.GetSection(PortalRoutingOptions.SectionName));

        // 2-DB Auth Separation: physically distinct SQL Server databases
        services.AddDbContext<EnterpriseIdentityDbContext>(options =>
            options.UseSqlServer(enterpriseAuthConn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

        services.AddDbContext<CustomerIdentityDbContext>(options =>
            options.UseSqlServer(customerAuthConn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

        services
            .AddIdentityCore<EnterpriseUser>(options =>
            {
                options.User.RequireUniqueEmail = false;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<EnterpriseRole>()
            .AddEntityFrameworkStores<EnterpriseIdentityDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddScoped<IUserClaimsPrincipalFactory<EnterpriseUser>, EnterpriseClaimsPrincipalFactory>();
        services.AddScoped<EnterpriseIdentityInitializer>();
        services.AddScoped<CustomerIdentityInitializer>();
        services.AddScoped<IEnterpriseAccessRoleService, EnterpriseAccessRoleService>();
        services.AddScoped<IEnterpriseAccessAccountService, EnterpriseAccessAccountService>();
        services.AddScoped<IEnterpriseTokenService, EnterpriseTokenService>();
        services.AddScoped<ICustomerAuthService, CustomerAuthService>();
        services.AddSingleton<EnterpriseSigningKeyProvider>();
        services.AddSingleton<CustomerSigningKeyProvider>();
        services.AddCascadingAuthenticationState();

        var routing = configuration.GetSection(PortalRoutingOptions.SectionName).Get<PortalRoutingOptions>() ?? new();
        var manageBase = routing.ManagementBasePath.TrimEnd('/');

        var authBuilder = services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = PlatformAuthSchemes.EnterpriseCookie;
                options.DefaultChallengeScheme = PlatformAuthSchemes.EnterpriseCookie;
                options.DefaultSignInScheme = PlatformAuthSchemes.EnterpriseCookie;
            })
            .AddCookie(PlatformAuthSchemes.EnterpriseCookie, options =>
            {
                options.Cookie.Name = "Kapson.Manage.Auth.v1";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.LoginPath = $"{manageBase}/login";
                options.AccessDeniedPath = $"{manageBase}/access-denied";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.Events.OnValidatePrincipal = async context =>
                {
                    var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrWhiteSpace(userId)) return;

                    var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<EnterpriseUser>>();
                    var user = await userManager.FindByIdAsync(userId);
                    if (user is null || !user.IsActive)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(PlatformAuthSchemes.EnterpriseCookie);
                        return;
                    }

                    // Live portal entitlement check (copied & extended from HRMS)
                    if (user.Portal != AccountPortal.Platform && !string.IsNullOrWhiteSpace(user.TenantKey))
                    {
                        var db = context.HttpContext.RequestServices.GetRequiredService<EnterpriseIdentityDbContext>();
                        var policy = await db.TenantChannelPolicies.AsNoTracking()
                            .SingleOrDefaultAsync(t => t.TenantKey == user.TenantKey);
                        if (policy is null || !policy.IsActive || !IsPortalEnabled(policy, user.Portal))
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(PlatformAuthSchemes.EnterpriseCookie);
                            return;
                        }
                    }

                    var principalFactory = context.HttpContext.RequestServices
                        .GetRequiredService<IUserClaimsPrincipalFactory<EnterpriseUser>>();
                    var current = await principalFactory.CreateAsync(user);
                    var oldPerms = context.Principal!.FindAll("permission").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var newPerms = current.FindAll("permission").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

                    if (!context.Principal.HasClaim("account_portal", user.Portal.ToString()) ||
                        context.Principal.HasClaim("must_change_password", "true") != user.MustChangePassword ||
                        !oldPerms.SetEquals(newPerms))
                    {
                        context.ReplacePrincipal(current);
                        context.ShouldRenew = true;
                    }
                };
                options.Events.OnRedirectToLogin = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }
                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }
                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            })
            .AddCookie(PlatformAuthSchemes.CustomerCookie, options =>
            {
                options.Cookie.Name = "Kapson.Store.Customer.v1";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.LoginPath = "/account";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
            })
            .AddJwtBearer(PlatformAuthSchemes.EnterpriseBearer, _ => { })
            .AddJwtBearer(PlatformAuthSchemes.CustomerBearer, _ => { });

        // Bind separate signing keys after DI container builds singletons
        services.AddOptions<JwtBearerOptions>(PlatformAuthSchemes.EnterpriseBearer)
            .Configure<EnterpriseSigningKeyProvider, IConfiguration>((jwt, keyProvider, cfg) =>
            {
                var opts = cfg.GetSection(EnterpriseTokenOptions.SectionName).Get<EnterpriseTokenOptions>() ?? new();
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = opts.Issuer,
                    ValidateAudience = true,
                    ValidAudience = opts.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyProvider.Key),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddOptions<JwtBearerOptions>(PlatformAuthSchemes.CustomerBearer)
            .Configure<CustomerSigningKeyProvider, IConfiguration>((jwt, keyProvider, cfg) =>
            {
                var opts = cfg.GetSection(CustomerTokenOptions.SectionName).Get<CustomerTokenOptions>() ?? new();
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = opts.Issuer,
                    ValidateAudience = true,
                    ValidAudience = opts.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyProvider.Key),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(PlatformPolicies.EnterpriseAuthenticated, p => p
                .AddAuthenticationSchemes(PlatformAuthSchemes.EnterpriseCookie)
                .RequireAuthenticatedUser()
                .RequireClaim("auth_zone", "enterprise")
                .RequireClaim("account_active", "true"));

            options.AddPolicy(PlatformPolicies.EnterpriseActive, p => p
                .AddAuthenticationSchemes(PlatformAuthSchemes.EnterpriseCookie)
                .RequireAuthenticatedUser()
                .RequireClaim("auth_zone", "enterprise")
                .RequireClaim("account_active", "true")
                .RequireClaim("must_change_password", "false"));

            options.AddPolicy(PlatformPolicies.PlatformAdmin, p => p
                .AddAuthenticationSchemes(PlatformAuthSchemes.EnterpriseCookie)
                .RequireAuthenticatedUser()
                .RequireRole(EnterpriseIdentityInitializer.AdministratorRole)
                .RequireClaim("account_portal", AccountPortal.Platform.ToString())
                .RequireClaim("account_active", "true")
                .RequireClaim("must_change_password", "false"));

            AddPortalPolicy(options, PlatformPolicies.DirectorPortal, AccountPortal.Director);
            AddPortalPolicy(options, PlatformPolicies.ErpPortal, AccountPortal.Erp);
            AddPortalPolicy(options, PlatformPolicies.FinancePortal, AccountPortal.Finance);
            AddPortalPolicy(options, PlatformPolicies.SupplyChainPortal, AccountPortal.SupplyChain);
            AddPortalPolicy(options, PlatformPolicies.OperationsPortal, AccountPortal.Operations);
            AddPortalPolicy(options, PlatformPolicies.VmPortal, AccountPortal.VisualMerchandising);
            AddPortalPolicy(options, PlatformPolicies.ProjectsPortal, AccountPortal.Projects);
            AddPortalPolicy(options, PlatformPolicies.PosPortal, AccountPortal.Pos);
            AddPortalPolicy(options, PlatformPolicies.MarketingPortal, AccountPortal.Marketing);
            AddPortalPolicy(options, PlatformPolicies.VendorPortal, AccountPortal.Vendor);
            AddPortalPolicy(options, PlatformPolicies.AssetPortal, AccountPortal.AssetAdmin);
            AddPortalPolicy(options, PlatformPolicies.SecurityItPortal, AccountPortal.SecurityIt);
            AddPortalPolicy(options, PlatformPolicies.CompliancePortal, AccountPortal.ComplianceQuality);
            AddPortalPolicy(options, PlatformPolicies.HrPortal, AccountPortal.Hr);
            AddPortalPolicy(options, PlatformPolicies.EmployeePortal, AccountPortal.Employee);

            options.AddPolicy(PlatformPolicies.CustomerAuthenticated, p => p
                .AddAuthenticationSchemes(PlatformAuthSchemes.CustomerCookie, PlatformAuthSchemes.CustomerBearer)
                .RequireAuthenticatedUser()
                .RequireClaim("auth_zone", "customer"));
        });

        return services;
    }

    private static void AddPortalPolicy(Microsoft.AspNetCore.Authorization.AuthorizationOptions options, string name, AccountPortal portal)
    {
        options.AddPolicy(name, p => p
            .AddAuthenticationSchemes(PlatformAuthSchemes.EnterpriseCookie)
            .RequireAuthenticatedUser()
            .RequireClaim("auth_zone", "enterprise")
            .RequireClaim("account_active", "true")
            .RequireClaim("must_change_password", "false")
            .RequireAssertion(ctx =>
                ctx.User.HasClaim("account_portal", portal.ToString()) ||
                ctx.User.HasClaim("account_portal", AccountPortal.Platform.ToString())));
    }

    public static bool IsPortalEnabled(TenantChannelPolicyEntity policy, AccountPortal portal) => portal switch
    {
        AccountPortal.Platform => true,
        AccountPortal.Director => policy.DirectorPortalEnabled,
        AccountPortal.Erp => policy.ErpPortalEnabled,
        AccountPortal.Finance => policy.FinancePortalEnabled,
        AccountPortal.SupplyChain => policy.SupplyChainPortalEnabled,
        AccountPortal.Operations => policy.OperationsPortalEnabled,
        AccountPortal.VisualMerchandising => policy.VmPortalEnabled,
        AccountPortal.Projects => policy.ProjectsPortalEnabled,
        AccountPortal.Pos => policy.PosPortalEnabled,
        AccountPortal.Marketing => policy.MarketingPortalEnabled,
        AccountPortal.Vendor => policy.VendorPortalEnabled,
        AccountPortal.AssetAdmin => policy.AssetsPortalEnabled,
        AccountPortal.SecurityIt => policy.SecurityItPortalEnabled,
        AccountPortal.ComplianceQuality => policy.CompliancePortalEnabled,
        AccountPortal.Hr => policy.HrPortalEnabled,
        AccountPortal.Employee => policy.EmployeePortalEnabled,
        _ => true
    };

    public static IEndpointRouteBuilder MapPlatformIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Enterprise /kapmanage authentication endpoints
        var enterprise = endpoints.MapGroup("/identity/kapmanage");

        enterprise.MapPost("/login", async (
            [FromForm] string userName,
            [FromForm] string password,
            [FromForm] string? returnUrl,
            SignInManager<EnterpriseUser> signInManager,
            UserManager<EnterpriseUser> userManager,
            EnterpriseIdentityDbContext db,
            Microsoft.Extensions.Options.IOptions<PortalRoutingOptions> routingOpts) =>
        {
            var basePath = routingOpts.Value.ManagementBasePath.TrimEnd('/');
            var user = await userManager.FindByNameAsync(userName.Trim());
            if (user is null || !user.IsActive)
                return Results.Redirect($"{basePath}/login?error=invalid");

            if (user.Portal != AccountPortal.Platform && !string.IsNullOrWhiteSpace(user.TenantKey))
            {
                var policy = await db.TenantChannelPolicies.AsNoTracking()
                    .SingleOrDefaultAsync(t => t.TenantKey == user.TenantKey);
                if (policy is null || !policy.IsActive || !IsPortalEnabled(policy, user.Portal))
                    return Results.Redirect($"{basePath}/login?error=disabled");
            }

            var result = await signInManager.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: true);
            if (!result.Succeeded)
                return Results.Redirect(result.IsLockedOut ? $"{basePath}/login?error=locked" : $"{basePath}/login?error=invalid");

            user.PreviousLoginUtc = user.LastLoginUtc;
            user.LastLoginUtc = DateTimeOffset.UtcNow;
            user.UpdatedUtc = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);

            if (user.MustChangePassword)
                return Results.Redirect($"{basePath}/change-password");

            if (!string.IsNullOrWhiteSpace(returnUrl) &&
                returnUrl.StartsWith("/", StringComparison.Ordinal) &&
                !returnUrl.StartsWith("//", StringComparison.Ordinal))
            {
                return Results.Redirect(returnUrl);
            }

            return Results.Redirect(basePath);
        }).AllowAnonymous();

        enterprise.MapPost("/change-password", async (
            HttpContext httpContext,
            [FromForm] string currentPassword,
            [FromForm] string newPassword,
            [FromForm] string confirmPassword,
            UserManager<EnterpriseUser> userManager,
            SignInManager<EnterpriseUser> signInManager,
            Microsoft.Extensions.Options.IOptions<PortalRoutingOptions> routingOpts) =>
        {
            var basePath = routingOpts.Value.ManagementBasePath.TrimEnd('/');
            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
                return Results.Redirect($"{basePath}/change-password?error=mismatch");

            var user = await userManager.GetUserAsync(httpContext.User);
            if (user is null) return Results.Redirect($"{basePath}/login");

            var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                var msg = Uri.EscapeDataString(string.Join(" ", result.Errors.Select(e => e.Description)));
                return Results.Redirect($"{basePath}/change-password?error={msg}");
            }

            user.MustChangePassword = false;
            user.PasswordChangedUtc = DateTimeOffset.UtcNow;
            user.UpdatedUtc = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            await signInManager.RefreshSignInAsync(user);
            return Results.Redirect(basePath);
        }).RequireAuthorization(PlatformPolicies.EnterpriseAuthenticated);

        enterprise.MapPost("/logout", async (
            HttpContext httpContext,
            Microsoft.Extensions.Options.IOptions<PortalRoutingOptions> routingOpts) =>
        {
            await httpContext.SignOutAsync(PlatformAuthSchemes.EnterpriseCookie);
            return Results.Redirect($"{routingOpts.Value.ManagementBasePath.TrimEnd('/')}/login");
        }).AllowAnonymous();

        // Zone A Customer Storefront endpoints (separate cookie & CustomerAuthDb!)
        var customer = endpoints.MapGroup("/identity/customer");

        customer.MapPost("/login", async (
            HttpContext httpContext,
            [FromForm] string identifier,
            [FromForm] string password,
            ICustomerAuthService customerAuth) =>
        {
            var (user, error) = await customerAuth.ValidateCredentialsAsync(identifier, password);
            if (user is null)
                return Results.Redirect($"/account?error={Uri.EscapeDataString(error ?? "Invalid credentials.")}");

            await SignInCustomerCookieAsync(httpContext, user);
            return Results.Redirect("/account?status=signed-in");
        }).AllowAnonymous();

        customer.MapPost("/register", async (
            HttpContext httpContext,
            [FromForm] string fullName,
            [FromForm] string email,
            [FromForm] string phoneNumber,
            [FromForm] string password,
            [FromForm] string? preferredStoreCode,
            ICustomerAuthService customerAuth) =>
        {
            var (profile, error) = await customerAuth.RegisterAsync(new RegisterCustomerRequest
            {
                FullName = fullName,
                Email = email,
                PhoneNumber = phoneNumber,
                Password = password,
                PreferredStoreCode = preferredStoreCode,
                MarketingConsent = true
            });

            if (profile is null)
                return Results.Redirect($"/account?tab=register&error={Uri.EscapeDataString(error ?? "Registration failed.")}");

            var (user, _) = await customerAuth.ValidateCredentialsAsync(email, password);
            if (user is not null) await SignInCustomerCookieAsync(httpContext, user);
            return Results.Redirect("/account?status=registered");
        }).AllowAnonymous();

        customer.MapPost("/logout", async (HttpContext httpContext) =>
        {
            await httpContext.SignOutAsync(PlatformAuthSchemes.CustomerCookie);
            return Results.Redirect("/");
        }).AllowAnonymous();

        return endpoints;
    }

    private static async Task SignInCustomerCookieAsync(HttpContext httpContext, CustomerUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email),
            new("auth_zone", "customer"),
            new("display_name", user.FullName),
            new("loyalty_tier", user.LoyaltyTier),
            new("preferred_store", user.PreferredStoreCode ?? string.Empty)
        };
        var identity = new ClaimsIdentity(claims, PlatformAuthSchemes.CustomerCookie);
        await httpContext.SignInAsync(PlatformAuthSchemes.CustomerCookie, new ClaimsPrincipal(identity));
    }
}

