using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Infraestructure.Persistence;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Infrastructure.Persistence.Repository;

public class CatalogoRepository : ICatalogoRepository
{
    private readonly AppDbContext _db;

    public CatalogoRepository(AppDbContext db) => _db = db;

    public async Task SubstituirAsync(Guid auditorId, IReadOnlyList<CatalogoProduto> produtos, CancellationToken ct)
    {
        await using var transacao = await _db.Database.BeginTransactionAsync(ct);

        await _db.CatalogoProdutos
            .Where(p => p.AuditorUsuarioId == auditorId)
            .ExecuteDeleteAsync(ct);

        _db.CatalogoProdutos.AddRange(produtos);
        await _db.SaveChangesAsync(ct);

        await transacao.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<CatalogoProduto>> ListarAsync(Guid auditorId, CancellationToken ct) =>
        await _db.CatalogoProdutos
            .AsNoTracking()
            .Where(p => p.AuditorUsuarioId == auditorId)
            .OrderBy(p => p.Codigo)
            .ToListAsync(ct);
}