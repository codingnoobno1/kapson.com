using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.BM.ITF;

/// <summary>
/// Business Manager interface for all 16 Kapsons Scope Document enterprise portals.
/// Enforces Scope Doc business rules (PSPD, Core vs Fashion discount caps, Auto TCS,
/// 45-day IST / Replenishment PO logic, Own-Brand EAN series, Agent-based ticket routing,
/// and Retail Core -> VISPL FinSys transactional outbox relay).
/// </summary>
public interface IEnterprisePortalManager
{
    Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default);
    Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default);
    Task SavePspdAllocationAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default);
    Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default);
    Task ApproveProcurementGrnAsync(long id, CancellationToken ct = default);
    Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default);
    Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> CreateCampaignAsync(string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default);
    Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default);
    Task<string> RouteDepartmentRequestAsync(string storeCode, string summary, string priority, CancellationToken ct = default);
    Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default);
    Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default);
    Task<(string SkuSeries, string EanPrefix)> GenerateOwnBrandProductionBatchAsync(string brandName, string category, string manufacturerName, int quantity, decimal directBillAmount, CancellationToken ct = default);
    Task<string> RecordPosBillSettlementAsync(string storeCode, string posMode, decimal totalAmount, int itemCount, string billedBy, CancellationToken ct = default);
    Task EnqueueOnlineOrderSettlementAsync(string orderNumber, string? fulfillingStoreCode, string paymentMethod, decimal totalAmount, CancellationToken ct = default);
    Task<ErpOutboxDispatchResultDto> DispatchErpOutboxToFinSysAsync(CancellationToken ct = default);
}
