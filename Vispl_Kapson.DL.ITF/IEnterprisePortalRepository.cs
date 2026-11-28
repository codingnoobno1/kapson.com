using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.DL.ITF;

public interface IEnterprisePortalRepository
{
    Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default);

    Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default);
    Task AddOrUpdatePspdAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default);
    Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default);
    Task<ProcurementOrderDto?> ApproveProcurementGrnAsync(long id, CancellationToken ct = default);
    Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default);
    Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default);
    Task CreateCampaignAsync(string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default);
    Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default);
    Task CreateRoutedTicketAsync(string storeCode, string summary, string routedDepartment, string priority, CancellationToken ct = default);
    Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default);
    Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default);
    Task<string> CreateOwnBrandBatchAsync(string brandName, string category, string manufacturerName, string skuSeries, string eanPrefix, int quantity, decimal directBillAmount, CancellationToken ct = default);
    Task EnqueueOutboxJournalAsync(JournalBatchEnvelope envelope, CancellationToken ct = default);
    Task<IReadOnlyList<(long Id, string EventType, string PayloadJson)>> TakePendingOutboxAsync(int take = 25, CancellationToken ct = default);
    Task MarkOutboxProcessedAsync(long id, CancellationToken ct = default);
    Task<int> ProcessPendingOutboxAsync(CancellationToken ct = default);
}
