using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Interface;

public interface ICatalogoRepository
{
    Task SubstituirAsync(Guid lojaId, IReadOnlyList<CatalogoProduto> produtos, CancellationToken ct);
    Task<IReadOnlyList<CatalogoProduto>> ListarAsync(Guid lojaId, CancellationToken ct);
}