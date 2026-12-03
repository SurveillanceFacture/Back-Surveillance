using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Interface;

public interface IConciliacaoRepository
{
    Task<Comparacao?> ObterComparacaoComDivergenciasAsync(long comparacaoId, CancellationToken ct);
    Task<IReadOnlyList<Divergencia>> ListarDivergenciasPorComparacaoAsync(long comparacaoId, CancellationToken ct);
    Task SalvarAsync(CancellationToken ct);
}