using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Dto.DashboardDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Service;

public class DashboardService
{
    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db) => _db = db;

    public async Task<DashboardResumoDto> ResumoAsync(FiltroDashboardDto filtro, Guid usuarioId, CancellationToken ct)
    {
        await ValidarLojaAsync(filtro.LojaId, usuarioId, ct);

        var (inicio, fim, explicito) = Intervalo(filtro);
        var duracao = fim - inicio;
        var inicioAnterior = inicio - duracao;

        var comparacoes = Comparacoes(usuarioId, filtro.LojaId);
        var noPeriodo = ComparacoesNo(comparacoes, inicio, fim, explicito);

        var analisadas = await noPeriodo.CountAsync(ct);
        var validadas = await noPeriodo.CountAsync(c => c.Status != StatusComparacao.ComDivergencias, ct);

        var anterior = await ComparacoesNo(comparacoes, inicioAnterior, inicio.AddTicks(-1), explicito).CountAsync(ct);

        var divergencias = DivergenciasNo(Divergencias(usuarioId, filtro.LojaId), inicio, fim, explicito);

        var totalDivergencias = await divergencias.CountAsync(ct);
        var abertas = await divergencias.CountAsync(
            d => d.Status != StatusDivergencia.Resolvida && d.Status != StatusDivergencia.Justificada, ct);

        var porGravidade = await divergencias
            .GroupBy(d => d.Gravidade)
            .Select(g => new GravidadeContagemDto { Gravidade = g.Key, Total = g.Count() })
            .ToListAsync(ct);

        var gravidades = Enum.GetValues<GravidadeDivergencia>()
            .OrderByDescending(g => (int)g)
            .Select(g => new GravidadeContagemDto
            {
                Gravidade = g,
                Total = porGravidade.FirstOrDefault(x => x.Gravidade == g)?.Total ?? 0
            })
            .ToList();

        var metaMensal = await MetaMensalAsync(usuarioId, filtro.LojaId, ct);
        int? metaPeriodo = metaMensal is null ? null : metaMensal.Value * MesesDoPeriodo(filtro, inicio, fim);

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
            PorGravidade = gravidades,
            MetaNotas = metaPeriodo,
            PercentualMeta = metaPeriodo is > 0
                ? (decimal?)Math.Round(analisadas * 100m / metaPeriodo.Value, 1)
                : null
        };
    }

    public async Task<DashboardEvolucaoDto> EvolucaoAsync(FiltroDashboardDto filtro, Guid usuarioId, CancellationToken ct)
    {
        await ValidarLojaAsync(filtro.LojaId, usuarioId, ct);

        var (inicio, fim, explicito) = Intervalo(filtro);

        var notasBrutas = await ComparacoesNo(Comparacoes(usuarioId, filtro.LojaId), inicio, fim, explicito)
            .Select(c => new
            {
                c.DataComparacao,
                c.DataEmissaoNota,
                Validada = c.Status != StatusComparacao.ComDivergencias
            })
            .ToListAsync(ct);

        var notas = notasBrutas
            .Select(n => new { Data = explicito ? n.DataEmissaoNota ?? n.DataComparacao : n.DataComparacao, n.Validada })
            .ToList();

        var divergenciasBrutas = await DivergenciasNo(Divergencias(usuarioId, filtro.LojaId), inicio, fim, explicito)
            .Select(d => new { d.DataDeteccao, DataEmissao = d.Comparacao.DataEmissaoNota })
            .ToListAsync(ct);

        var datasDivergencias = divergenciasBrutas
            .Select(d => explicito ? d.DataEmissao ?? d.DataDeteccao : d.DataDeteccao)
            .ToList();

        var metaMensal = await MetaMensalAsync(usuarioId, filtro.LojaId, ct);
        var meses = new List<EvolucaoMesDto>();
        for (var m = new DateTime(inicio.Year, inicio.Month, 1, 0, 0, 0, DateTimeKind.Utc);
             m <= fim;
             m = m.AddMonths(1))
        {
            var doMes = notas.Where(n => n.Data.Year == m.Year && n.Data.Month == m.Month).ToList();

            meses.Add(new EvolucaoMesDto
            {
                Mes = $"{m:yyyy-MM}",
                NotasAnalisadas = doMes.Count,
                NotasValidadas = doMes.Count(n => n.Validada),
                Divergencias = datasDivergencias.Count(d => d.Year == m.Year && d.Month == m.Month),
                Meta = metaMensal
            });
        }

        return new DashboardEvolucaoDto { Periodo = filtro.Periodo, Meses = meses };
    }


    private static IQueryable<Comparacao> ComparacoesNo(
        IQueryable<Comparacao> q, DateTime inicio, DateTime fim, bool porEmissao)
        => porEmissao
            ? q.Where(c => c.DataEmissaoNota != null && c.DataEmissaoNota >= inicio && c.DataEmissaoNota <= fim)
            : q.Where(c => c.DataComparacao >= inicio && c.DataComparacao <= fim);

    private static IQueryable<Divergencia> DivergenciasNo(
        IQueryable<Divergencia> q, DateTime inicio, DateTime fim, bool porEmissao)
        => porEmissao
            ? q.Where(d => d.Comparacao.DataEmissaoNota != null
                        && d.Comparacao.DataEmissaoNota >= inicio
                        && d.Comparacao.DataEmissaoNota <= fim)
            : q.Where(d => d.DataDeteccao >= inicio && d.DataDeteccao <= fim);

    private static int MesesDoPeriodo(FiltroDashboardDto filtro, DateTime inicio, DateTime fim)
    {
        if (!string.IsNullOrEmpty(filtro.De) || !string.IsNullOrEmpty(filtro.Ate))
            return (fim.Year - inicio.Year) * 12 + fim.Month - inicio.Month + 1;

        return filtro.Periodo switch
        {
            PeriodoDashboard.Trimestre => 3,
            PeriodoDashboard.Semestre => 6,
            _ => 1
        };
    }

    // Soma das metas mensais das lojas ativas do auditor ou gerente (ou só da loja filtrada). null = ninguém definiu meta.
    private async Task<int?> MetaMensalAsync(Guid usuarioId, Guid? lojaId, CancellationToken ct)
    {
        var q = _db.Lojas.AsNoTracking()
            .Where(l => (l.AuditorUsuarioId == usuarioId || l.GerenteUsuarioId == usuarioId) && l.StatusLoja && l.MetaMensalNotas != null);

        if (lojaId.HasValue) q = q.Where(l => l.LojaId == lojaId.Value);

        var metas = await q.Select(l => l.MetaMensalNotas!.Value).ToListAsync(ct);
        return metas.Count == 0 ? null : metas.Sum();
    }

    private static (DateTime Inicio, DateTime Fim, bool Explicito) Intervalo(FiltroDashboardDto filtro)
    {
        var temDe = !string.IsNullOrWhiteSpace(filtro.De);
        var temAte = !string.IsNullOrWhiteSpace(filtro.Ate);

        if (temDe || temAte)
        {
            var de = ParseMes(temDe ? filtro.De! : filtro.Ate!);
            var ate = ParseMes(temAte ? filtro.Ate! : filtro.De!);

            if (de > ate) throw new DomainException("O início do período não pode ser depois do fim.");

            // fim = último instante do mês final
            return (de, ate.AddMonths(1).AddTicks(-1), true);
        }

        var agora = DateTime.UtcNow;
        var inicio = filtro.Periodo switch
        {
            PeriodoDashboard.Trimestre => agora.AddMonths(-3),
            PeriodoDashboard.Semestre => agora.AddMonths(-6),
            _ => agora.AddDays(-30)
        };
        return (inicio, agora, false);
    }

    private static DateTime ParseMes(string texto)
    {
        var p = texto.Split('-');
        return new DateTime(int.Parse(p[0]), int.Parse(p[1]), 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private IQueryable<Comparacao> Comparacoes(Guid usuarioId, Guid? lojaId)
    {
        var q = _db.Comparacoes.AsNoTracking().Where(c => c.Loja.AuditorUsuarioId == usuarioId || c.Loja.GerenteUsuarioId == usuarioId);
        return lojaId.HasValue ? q.Where(c => c.LojaId == lojaId.Value) : q;
    }

    private IQueryable<Divergencia> Divergencias(Guid usuarioId, Guid? lojaId)
    {
        var q = _db.Divergencias.AsNoTracking().Where(d => d.Comparacao.Loja.AuditorUsuarioId == usuarioId || d.Comparacao.Loja.GerenteUsuarioId == usuarioId);
        return lojaId.HasValue ? q.Where(d => d.Comparacao.LojaId == lojaId.Value) : q;
    }

    private async Task ValidarLojaAsync(Guid? lojaId, Guid usuarioId, CancellationToken ct)
    {
        if (!lojaId.HasValue) return;

        var ok = await _db.Lojas.AnyAsync(
            l => l.LojaId == lojaId.Value && (l.AuditorUsuarioId == usuarioId || l.GerenteUsuarioId == usuarioId), ct);

        if (!ok) throw new DomainException.NaoEncontradoException("Loja não encontrada.");
    }
}