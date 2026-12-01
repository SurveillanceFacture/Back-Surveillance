using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Interface;

public interface ICatalogoRepository
{
    Task SubstituirAsync(Guid auditorId, IReadOnlyList<CatalogoProduto> produtos, CancellationToken ct);

    Task<IReadOnlyList<CatalogoProduto>> ListarAsync(Guid auditorId, CancellationToken ct);
}