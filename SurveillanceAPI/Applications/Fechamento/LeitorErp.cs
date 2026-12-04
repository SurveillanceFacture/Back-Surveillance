using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Fechamento;

public sealed record ItemLancamentoErp(string Produto, decimal Quantidade);

public sealed record LancamentoErp(
    string Id, string Chave, Guid LojaId, string Competencia, TipoNotaFiscal Tipo,
    DateTimeOffset DataLancamento, decimal Valor, string? ParceiroCnpj,
    IReadOnlyList<ItemLancamentoErp> Itens);

public class LeitorErp
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;

    public LeitorErp(AppDbContext db) => _db = db;

    public async Task<List<LancamentoErp>> LerAsync(IReadOnlyCollection<Guid> idsLojas, CancellationToken ct)
    {
        var meses = await _db.ErpMeses
            .AsNoTracking()
            .Where(e => idsLojas.Contains(e.LojaId))
            .Select(e => new { e.ErpMesId, e.LojaId, e.Competencia })
            .ToListAsync(ct);

        var lancamentos = new List<LancamentoErp>();

        foreach (var mes in meses)
        {
            ct.ThrowIfCancellationRequested();

            var conteudo = await _db.ErpMeses
                .AsNoTracking()
                .Where(e => e.ErpMesId == mes.ErpMesId)
                .Select(e => e.Conteudo)
                .FirstAsync(ct);

            var erp = JsonSerializer.Deserialize<MovimentacaoErpDto>(conteudo, Opcoes);
            if (erp?.Movimentacoes is null) continue;

            foreach (var m in erp.Movimentacoes)
            {
                var tipo = TipoDe(m.Tipo);
                if (tipo is null) continue;

                var chave = ChaveDfe.Normalizar(m.Documento?.Chave);
                if (chave.Length == 0) chave = "sem-chave:" + m.IdLancamento;

                var itens = (m.Itens ?? new List<ItemMovimentacaoErpDto>())
                    .Select(i => new ItemLancamentoErp((i.CodigoProduto ?? string.Empty).Trim(), i.Quantidade))
                    .ToList();

                lancamentos.Add(new LancamentoErp(
                    m.IdLancamento, chave, mes.LojaId, mes.Competencia, tipo.Value,
                    m.DataLancamento, m.ValorTotal,
                    string.IsNullOrWhiteSpace(m.ParceiroCnpj) ? null : Digitos.Somente(m.ParceiroCnpj),
                    itens));
            }
        }

        return lancamentos;
    }

    private static TipoNotaFiscal? TipoDe(string? tipo) =>
        string.Equals(tipo, "SAIDA", StringComparison.OrdinalIgnoreCase) ? TipoNotaFiscal.Venda
        : string.Equals(tipo, "ENTRADA", StringComparison.OrdinalIgnoreCase) ? TipoNotaFiscal.Compra
        : null;
}