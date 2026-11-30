using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

public sealed class RetailOperationsManager(IRetailOperationsRepository repo) : IRetailOperationsManager
{
    public Task<PosCounterDashboardDto> GetPosCounterAsync(string storeCode, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetPosCounterAsync(storeCode, tenantKey, ct);

    public Task<(bool Succeeded, string Message, PosBillSummaryDto? Bill)> PostPosBillAsync(PostPosBillRequest request, string cashierName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.PostPosBillAsync(request, cashierName, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> ReturnPosBillAsync(long billId, string actorName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.ReturnPosBillAsync(billId, actorName, tenantKey, ct);

    public Task<ReplenishmentDashboardDto> GetReplenishmentDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetReplenishmentDashboardAsync(tenantKey, ct);

    public Task<(bool Succeeded, string Message)> ExecuteReplenishmentPoAsync(string brandCode, string storeCode, string skuCode, int quantity, string actorName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.ExecuteReplenishmentPoAsync(brandCode, storeCode, skuCode, quantity, actorName, tenantKey, ct);

    public Task<VendorB2bDashboardDto> GetVendorDashboardAsync(string? brandFilter = null, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetVendorDashboardAsync(brandFilter, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> AcknowledgeVendorPoAsync(long poId, string brandSoNumber, string actorName, CancellationToken ct = default) =>
        repo.AcknowledgeVendorPoAsync(poId, brandSoNumber, actorName, ct);
}
