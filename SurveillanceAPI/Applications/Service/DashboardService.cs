using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.DashboardDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Service;

// Indicadores do Painel Executivo. Só considera as lojas do auditor logado.
// Fora do escopo desta versão: impacto financeiro e meta mensal.
public class DashboardService
{
    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db) => _db = db;

    public async Task<DashboardResumoDto> ResumoAsync(FiltroDashboardDto filtro, Guid usuarioId, CancellationToken ct)
    {
        await ValidarLojaAsync(filtro.LojaId, usuarioId, ct);

        var (inicio, fim) = Intervalo(filtro.Periodo);
        var duracao = fim - inicio;
        var inicioAnterior = inicio - duracao;

        var comparacoes = Comparacoes(usuarioId, filtro.LojaId);
        var noPeriodo = comparacoes.Where(c => c.DataComparacao >= inicio && c.DataComparacao <= fim);

        var analisadas = await noPeriodo.CountAsync(ct);
        var validadas = await noPeriodo.CountAsync(c => c.Status != StatusComparacao.ComDivergencias, ct);
        var anterior = await comparacoes.CountAsync(
            c => c.DataComparacao >= inicioAnterior && c.DataComparacao < inicio, ct);

        var divergencias = Divergencias(usuarioId, filtro.LojaId)
            .Where(d => d.DataDeteccao >= inicio && d.DataDeteccao <= fim);

        var totalDivergencias = await divergencias.CountAsync(ct);
        var abertas = await divergencias.CountAsync(
            d => d.Status != StatusDivergencia.Resolvida && d.Status != StatusDivergencia.Justificada, ct);

        var porGravidade = await divergencias
            .GroupBy(d => d.Gravidade)
            .Select(g => new GravidadeContagemDto { Gravidade = g.Key, Total = g.Count() })
            .ToListAsync(ct);

        // Sempre devolve as 4 gravidades (mesmo zeradas), da mais grave para a menos grave.
        var gravidades = Enum.GetValues<GravidadeDivergencia>()
            .OrderByDescending(g => (int)g)
            .Select(g => new GravidadeContagemDto
            {
                Gravidade = g,
                Total = porGravidade.FirstOrDefault(x => x.Gravidade == g)?.Total ?? 0
            })
            .ToList();

        return new DashboardResumoDto
        {
            Periodo = filtro.Periodo,
            Inicio = inicio,
            Fim = fim,
            NotasAnalisadas = analisadas,
            VariacaoNotasPercentual = anterior == 0
                ? null
                : Math.Round((analisadas - anterior) * 100m / anterior, 1),
            NotasValidadas = validadas,
            PercentualValidadas = analisadas == 0 ? 0m : Math.Round(validadas * 100m / analisadas, 1),
            NotasComDivergencias = analisadas - validadas,
            TotalDivergencias = totalDivergencias,
            DivergenciasAbertas = abertas,
            PorGravidade = gravidades
        };
    }

    public async Task<DashboardEvolucaoDto> EvolucaoAsync(FiltroDashboardDto filtro, Guid usuarioId, CancellationToken ct)
    {
        await ValidarLojaAsync(filtro.LojaId, usuarioId, ct);

        var (inicio, fim) = Intervalo(filtro.Periodo);

        // Só as colunas necessárias; o agrupamento por mês é feito em memória.
        var notas = await Comparacoes(usuarioId, filtro.LojaId)
            .Where(c => c.DataComparacao >= inicio && c.DataComparacao <= fim)
            .Select(c => new { c.DataComparacao, Validada = c.Status != StatusComparacao.ComDivergencias })
            .ToListAsync(ct);

        var datasDivergencias = await Divergencias(usuarioId, filtro.LojaId)
            .Where(d => d.DataDeteccao >= inicio && d.DataDeteccao <= fim)
            .Select(d => d.DataDeteccao)
            .ToListAsync(ct);

        var meses = new List<EvolucaoMesDto>();
        for (var m = new DateTime(inicio.Year, inicio.Month, 1, 0, 0, 0, DateTimeKind.Utc);
             m <= fim;
             m = m.AddMonths(1))
        {
            var doMes = notas.Where(n => n.DataComparacao.Year == m.Year && n.DataComparacao.Month == m.Month).ToList();

            meses.Add(new EvolucaoMesDto
            {
                Mes = $"{m:yyyy-MM}",
                NotasAnalisadas = doMes.Count,
                NotasValidadas = doMes.Count(n => n.Validada),
                Divergencias = datasDivergencias.Count(d => d.Year == m.Year && d.Month == m.Month)
            });
        }

        return new DashboardEvolucaoDto { Periodo = filtro.Periodo, Meses = meses };
    }

    // ------------------------------------------------------------------ apoio

    private static (DateTime Inicio, DateTime Fim) Intervalo(PeriodoDashboard periodo)
    {
        var fim = DateTime.UtcNow;
        var inicio = periodo switch
        {
            PeriodoDashboard.Trimestre => fim.AddMonths(-3),
            PeriodoDashboard.Semestre => fim.AddMonths(-6),
            _ => fim.AddDays(-30)
        };
        return (inicio, fim);
    }

    private IQueryable<Comparacao> Comparacoes(Guid usuarioId, Guid? lojaId)
    {
        var q = _db.Comparacoes.AsNoTracking().Where(c => c.Loja.AuditorUsuarioId == usuarioId);
        return lojaId.HasValue ? q.Where(c => c.LojaId == lojaId.Value) : q;
    }

    private IQueryable<Divergencia> Divergencias(Guid usuarioId, Guid? lojaId)
    {
        var q = _db.Divergencias.AsNoTracking().Where(d => d.Comparacao.Loja.AuditorUsuarioId == usuarioId);
        return lojaId.HasValue ? q.Where(d => d.Comparacao.LojaId == lojaId.Value) : q;
    }

    // Loja que não é do auditor = "não encontrada" (não revela que existe).
    private async Task ValidarLojaAsync(Guid? lojaId, Guid usuarioId, CancellationToken ct)
    {
        if (!lojaId.HasValue) return;

        var ok = await _db.Lojas.AnyAsync(
            l => l.LojaId == lojaId.Value && l.AuditorUsuarioId == usuarioId, ct);

        if (!ok) throw new DomainException.NaoEncontradoException("Loja não encontrada.");
    }
}
