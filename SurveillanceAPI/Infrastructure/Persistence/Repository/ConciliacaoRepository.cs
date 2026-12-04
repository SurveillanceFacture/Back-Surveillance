using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Infraestructure.Persistence;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Infrastructure.Persistence.Repository
{
    public class ConciliacaoRepository : IConciliacaoRepository
    {
        private readonly AppDbContext _context;

        public ConciliacaoRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task<Comparacao?> ObterComparacaoComDivergenciasAsync(long comparacaoId, CancellationToken ct) =>
        _context.Comparacoes 
            .Include(c => c.Divergencias)
            .FirstOrDefaultAsync(c => c.ComparacaoId == comparacaoId, ct);

        public async Task<IReadOnlyList<Divergencia>> ListarDivergenciasPorComparacaoAsync(long comparacaoId, CancellationToken ct) =>
            await _context.Divergencias
                .AsNoTracking()
                .Where(d => d.ComparacaoId == comparacaoId)
                .OrderByDescending(d => d.ImpactoFinanceiro)
                .ToListAsync(ct);

        public Task SalvarAsync(CancellationToken ct) =>
            _context.SaveChangesAsync(ct);



    }

}
