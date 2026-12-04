using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Ranking;

// Une as divergências guardadas pelo upload com os lançamentos do ERP que não têm nota (esses não viram
// divergência no upload, porque não há nota para analisar) e entrega à conta pura.
public class RankingService
{
    private const string TipoNcm = "NcmDiferente";
    private const string TipoLancamentoSemNota = "LancamentoSemNota";

    private readonly AppDbContext _db;
    private readonly LeitorErp _erp;

    public RankingService(AppDbContext db, LeitorErp erp)
    {
        _db = db;
        _erp = erp;
    }

    public async Task<ResultadoRanking> CalcularAsync(
        Guid auditorId, string? inicio, string? fim, CancellationToken ct)
    {
        inicio = FechamentoService.Validar(inicio, "inicio");
        fim = FechamentoService.Validar(fim, "fim");

        if (inicio is not null && fim is not null && string.CompareOrdinal(inicio, fim) > 0)
            throw new DomainException("O início do período não pode ser depois do fim.");

        var lojas = await _db.Lojas
            .AsNoTracking()
            .Where(l => l.AuditorUsuarioId == auditorId)
            .Select(l => new { l.LojaId, l.RazaoSocial })
            .ToListAsync(ct);

        var nomes = lojas.ToDictionary(l => l.LojaId, l => l.RazaoSocial);
        var idsLojas = nomes.Keys.ToList();

        var problemas = new List<ProblemaRanking>();

        // ---- divergências guardadas (mês = mês de emissão da nota; fornecedor = emitente da compra) ----
        var divergencias = await (
                from d in _db.Divergencias.AsNoTracking()
                join c in _db.Comparacoes.AsNoTracking() on d.ComparacaoId equals c.ComparacaoId
                join n in _db.NotasFiscaisRegistradas.AsNoTracking()
                    on new { c.LojaId, Chave = c.ChaveDocumento } equals new { n.LojaId, n.Chave }
                where c.AuditorUsuarioId == auditorId
                select new
                {
                    d.Tipo,
                    d.ImpactoFinanceiro,
                    c.LojaId,
                    n.Competencia,
                    TipoNota = n.Tipo,
                    c.CnpjEmitente,
                    c.NomeEmitente
                })
            .ToListAsync(ct);

        foreach (var d in divergencias)
        {
            var compra = d.TipoNota == TipoNotaFiscal.Compra;
            var cnpj = compra ? Digitos.Somente(d.CnpjEmitente) : string.Empty;

            problemas.Add(new ProblemaRanking(
                d.Tipo ?? "Outro", d.LojaId, d.Competencia,
                cnpj.Length == 0 ? null : cnpj, compra ? d.NomeEmitente : null,
                d.ImpactoFinanceiro ?? 0m,
                EhExposicao: d.Tipo == TipoNcm));
        }

        // ---- lançamentos do ERP sem nota (mês = mês do lançamento; fornecedor = parceiro do lançamento) ----
        var chavesComNota = (await _db.NotasFiscaisRegistradas
                .AsNoTracking()
                .Where(n => n.AuditorUsuarioId == auditorId && idsLojas.Contains(n.LojaId))
                .Select(n => n.Chave)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var nomesFornecedor = (await _db.NotasFiscaisRegistradas
                .AsNoTracking()
                .Where(n => n.AuditorUsuarioId == auditorId && n.Tipo == TipoNotaFiscal.Compra)
                .Select(n => new { n.CnpjEmitente, n.NomeEmitente })
                .Distinct()
                .ToListAsync(ct))
            .Where(n => !string.IsNullOrWhiteSpace(n.NomeEmitente))
            .GroupBy(n => Digitos.Somente(n.CnpjEmitente))
            .ToDictionary(g => g.Key, g => g.First().NomeEmitente!);

        var semNota = (await _erp.LerAsync(idsLojas, ct))
            .GroupBy(l => l.Chave, StringComparer.Ordinal)
            .Where(g => !chavesComNota.Contains(g.Key))
            // um lançamento por chave: o excesso é "duplicado", não um problema novo
            .Select(g => g.OrderBy(l => l.DataLancamento).ThenBy(l => l.Id, StringComparer.Ordinal).First());

        foreach (var l in semNota)
        {
            var compra = l.Tipo == TipoNotaFiscal.Compra;
            var cnpj = compra ? Digitos.Somente(l.ParceiroCnpj) : string.Empty;

            problemas.Add(new ProblemaRanking(
                TipoLancamentoSemNota, l.LojaId, l.Competencia,
                cnpj.Length == 0 ? null : cnpj,
                cnpj.Length == 0 ? null : nomesFornecedor.GetValueOrDefault(cnpj),
                l.Valor, EhExposicao: false));
        }

        return RankingCalculo.Calcular(problemas, nomes, inicio, fim);
    }
}