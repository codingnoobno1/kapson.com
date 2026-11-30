using Vispl_Kapson.Contracts.Enterprise;

namespace Vispl_Kapson.DL.ITF;

public interface IRetailOperationsRepository
{
    Task<PosCounterDashboardDto> GetPosCounterAsync(string storeCode, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message, PosBillSummaryDto? Bill)> PostPosBillAsync(PostPosBillRequest request, string cashierName, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> ReturnPosBillAsync(long billId, string actorName, string tenantKey = "kapson", CancellationToken ct = default);

    Task<ReplenishmentDashboardDto> GetReplenishmentDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> ExecuteReplenishmentPoAsync(string brandCode, string storeCode, string skuCode, int quantity, string actorName, string tenantKey = "kapson", CancellationToken ct = default);

    Task<VendorB2bDashboardDto> GetVendorDashboardAsync(string? brandFilter = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> AcknowledgeVendorPoAsync(long poId, string brandSoNumber, string actorName, CancellationToken ct = default);
}
