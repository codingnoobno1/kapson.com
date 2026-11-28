using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.Identity.Shared;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Deterministic, strictly RBAC-enforced post-login destination resolver for the common /kapmanage login screen.
/// - Deep-link returnUrl (including OIDC /connect/authorize) is honored first.
/// - Explicit targetPortal selection is verified against userPortal RBAC and live tenant channel policy.
/// - Single-portal users auto-land directly in their authorized workspace; Platform Admins land in the Portal Chooser.
/// </summary>
public static class PortalLandingResolver
{
    public static string ResolvePostLoginRedirect(
        AccountPortal userPortal,
        string? requestedReturnUrl,
        string? requestedTargetPortal,
        TenantChannelPolicyEntity? policy,
        PortalRoutingOptions routing)
    {
        var basePath = routing.ManagementBasePath.TrimEnd('/');

        if (!string.IsNullOrWhiteSpace(requestedReturnUrl) &&
            requestedReturnUrl.StartsWith("/", StringComparison.Ordinal) &&
            !requestedReturnUrl.StartsWith("//", StringComparison.Ordinal) &&
            !requestedReturnUrl.StartsWith($"{basePath}/login", StringComparison.OrdinalIgnoreCase))
        {
            return requestedReturnUrl;
        }

        if (!string.IsNullOrWhiteSpace(requestedTargetPortal) &&
            !string.Equals(requestedTargetPortal.Trim(), "auto", StringComparison.OrdinalIgnoreCase) &&
            Enum.TryParse<AccountPortal>(requestedTargetPortal.Trim(), ignoreCase: true, out var chosenPortal))
        {
            var canAccessChosen = userPortal == AccountPortal.Platform || userPortal == chosenPortal;
            var isEnabled = policy is null || PlatformIdentityExtensions.IsPortalEnabled(policy, chosenPortal);
            if (canAccessChosen && isEnabled)
            {
                return ResolvePortalDefaultPath(chosenPortal, routing);
            }

            return userPortal == AccountPortal.Platform
                ? basePath
                : $"{ResolvePortalDefaultPath(userPortal, routing)}?notice=routed_home";
        }

        return userPortal == AccountPortal.Platform
            ? basePath
            : ResolvePortalDefaultPath(userPortal, routing);
    }

    public static string ResolvePortalDefaultPath(AccountPortal portal, PortalRoutingOptions routing)
    {
        var descriptor = PortalRegistry.All.FirstOrDefault(p => p.Portal == portal);
        return descriptor is not null
            ? routing.ManagementPath(descriptor.DefaultPath)
            : routing.ManagementPath();
    }
}
