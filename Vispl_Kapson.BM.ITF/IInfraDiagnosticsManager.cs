using Vispl_Kapson.Contracts.Platform;

namespace Vispl_Kapson.BM.ITF;

/// <summary>
/// Business boundary for infrastructure diagnostics so UI never references EF Core DbContexts directly.
/// </summary>
public interface IInfraDiagnosticsManager
{
    Task<InfraDiagnosticsDto> GetDiagnosticsAsync(CancellationToken ct = default);
    Task<InfraDiagnosticsDto> GetDiagnosticsAsync(bool includeExternalHrms, CancellationToken ct = default);
}
