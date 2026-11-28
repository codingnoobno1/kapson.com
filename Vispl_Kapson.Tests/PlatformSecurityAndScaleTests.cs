using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.DL.Caching;
using Vispl_Kapson.Identity.Enterprise;
using Vispl_Kapson.VO.Retail;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class PlatformSecurityAndScaleTests
{
    [Theory]
    [InlineData("KPS-ERP-0101", "Manish Mathur", true)]
    [InlineData("KPS-FIN-0801", "Priya Sharma", true)]
    [InlineData("VND-TH-0401", "Rohan Verma", true)]
    [InlineData("manish.mathur", "Manish Mathur", false)]
    [InlineData("priya_01", "Priya Sharma", false)]
    [InlineData("sharma99", "Priya Sharma", false)]
    public void NonNameUsernamePolicy_enforces_scope_section_4_4(string userName, string displayName, bool expectedValid)
    {
        var (ok, _) = NonNameUsernamePolicy.Validate(userName, displayName);
        Assert.Equal(expectedValid, ok);
    }

    [Fact]
    public void PermissionCatalog_isolates_permissions_strictly_across_all_16_portals()
    {
        Assert.True(EnterprisePermissionCatalog.IsValid("FIN.VOUCHERS.POST", AccountPortal.Finance));
        Assert.False(EnterprisePermissionCatalog.IsValid("FIN.VOUCHERS.POST", AccountPortal.Vendor));
        Assert.False(EnterprisePermissionCatalog.IsValid("FIN.VOUCHERS.POST", AccountPortal.Pos));

        Assert.True(EnterprisePermissionCatalog.IsValid("VM.PSPD.MANAGE", AccountPortal.VisualMerchandising));
        Assert.True(EnterprisePermissionCatalog.IsValid("PROJ.OPENING.MANAGE", AccountPortal.Projects));
        Assert.True(EnterprisePermissionCatalog.IsValid("DIR.DIGITAL.VIEW", AccountPortal.Director));
        Assert.True(EnterprisePermissionCatalog.IsValid("SCM.PRODUCTION.MANAGE", AccountPortal.SupplyChain));
        Assert.True(EnterprisePermissionCatalog.IsValid("MKT.CAMPAIGNS.MANAGE", AccountPortal.Marketing));
        Assert.True(EnterprisePermissionCatalog.IsValid("SEC.ROUTING.MANAGE", AccountPortal.SecurityIt));
        Assert.True(EnterprisePermissionCatalog.IsValid("COMP.CS.MANAGE", AccountPortal.ComplianceQuality));
        Assert.True(EnterprisePermissionCatalog.IsValid("VENDOR.POSO.EXCHANGE", AccountPortal.Vendor));
        Assert.False(EnterprisePermissionCatalog.IsValid("PLATFORM.TENANTS.MANAGE", AccountPortal.Erp));
        Assert.True(EnterprisePermissionCatalog.IsValid("ASSET.REGISTRY.MANAGE", AccountPortal.AssetAdmin));
    }

    [Fact]
    public async Task StockHoldStore_prevents_overselling_under_concurrent_checkout()
    {
        var store = new InMemoryStockHoldStore();
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => store.TryReserveAsync("STR-CHD-01", "TH-CHMB-IND-L", 1, maxAvailable: 4, TimeSpan.FromMinutes(5)))
            .ToArray();

        var results = await Task.WhenAll(tasks);
        Assert.Equal(4, results.Count(r => r));
        Assert.Equal(4, await store.GetReservedAsync("STR-CHD-01", "TH-CHMB-IND-L"));

        await store.ReleaseAsync("STR-CHD-01", "TH-CHMB-IND-L", 2);
        Assert.Equal(2, await store.GetReservedAsync("STR-CHD-01", "TH-CHMB-IND-L"));
    }

    [Fact]
    public void PortalRegistry_covers_all_16_management_portals_from_scope_docs()
    {
        var portals = PortalRegistry.All.Select(p => p.Portal).ToHashSet();
        Assert.Equal(16, portals.Count);
        Assert.Contains(AccountPortal.Platform, portals);
        Assert.Contains(AccountPortal.Director, portals);
        Assert.Contains(AccountPortal.Erp, portals);
        Assert.Contains(AccountPortal.Finance, portals);
        Assert.Contains(AccountPortal.SupplyChain, portals);
        Assert.Contains(AccountPortal.Operations, portals);
        Assert.Contains(AccountPortal.VisualMerchandising, portals);
        Assert.Contains(AccountPortal.Projects, portals);
        Assert.Contains(AccountPortal.Pos, portals);
        Assert.Contains(AccountPortal.Marketing, portals);
        Assert.Contains(AccountPortal.Vendor, portals);
        Assert.Contains(AccountPortal.AssetAdmin, portals);
        Assert.Contains(AccountPortal.SecurityIt, portals);
        Assert.Contains(AccountPortal.ComplianceQuality, portals);
        Assert.Contains(AccountPortal.Hr, portals);
        Assert.Contains(AccountPortal.Employee, portals);
    }

    [Fact]
    public void ScopeDoc_business_rules_VO_enforces_PSPD_IST_TCS_and_CoreVsFashion()
    {
        // Scope Doc §5.2 PSPD worked example
        var usPolo = new PspdMetricVO("STR-01", "Flagship", "US Polo", "Shirts", 700m, 100m);
        var tommy = new PspdMetricVO("STR-01", "Flagship", "Tommy Hilfiger", "Shirts", 2000m, 110m);
        Assert.True(usPolo.Pspd > tommy.Pspd);
        Assert.Equal("A", usPolo.Grade);

        // Scope Doc §8.3 Replenishment vs 45-Day IST Decision Logic
        var freshPo = new ReplenishmentDecisionVO("KPS-1", "STR-01", 8, 20, 48, 15, true, true, 10);
        Assert.StartsWith("Auto Replenishment PO", freshPo.RecommendedAction);

        var istEligible = new ReplenishmentDecisionVO("KPS-2", "STR-02", 6, 18, 40, 50, true, false, 30);
        Assert.StartsWith("Inter-Store Transfer", istEligible.RecommendedAction);

        var buyerReview = new ReplenishmentDecisionVO("KPS-3", "STR-03", 6, 18, 40, 20, false, false, 30);
        Assert.Equal("Buyer Review Queue", buyerReview.RecommendedAction);

        // Scope Doc §6.1 PR-10 Tolerance & §6.3 Auto TCS
        var overBill = new BrandPurchaseBillVO("PO-1", "Levi's", 100, 120, 12m, 200000m);
        Assert.True(overBill.ExceedsTolerance);
        Assert.Equal(200m, overBill.AutoTcsAmountInr);

        // Scope Doc §4.1 PM-04 Core vs Fashion discount guardrail
        Assert.False(new DiscountRuleCheckVO("Core", 25m).IsCompliant);
        Assert.True(new DiscountRuleCheckVO("Fashion", 25m).IsCompliant);
    }

    [Fact]
    public void PortalRoutingOptions_supports_configurable_management_path()
    {
        var routing = new PortalRoutingOptions { ManagementBasePath = "/kapmanage" };
        Assert.Equal("/kapmanage", routing.ManagementPath());
        Assert.Equal("/kapmanage/finance", routing.ManagementPath("finance"));

        routing.ManagementBasePath = "/portal";
        Assert.Equal("/portal/vm", routing.ManagementPath("vm"));
    }
}
