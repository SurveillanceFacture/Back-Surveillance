using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Estoque;

// Junta o que está no banco (estoque inicial, catálogo, notas, cancelamentos e ERP) e entrega à conta pura.
public class EstoqueService
{
    private readonly AppDbContext _db;
    private readonly LeitorErp _erp;

    public EstoqueService(AppDbContext db, LeitorErp erp)
    {
        _db = db;
        _erp = erp;
    }

    // ate = último mês (AAAA-MM) que entra na conta. Sem valor: o último mês de ERP guardado.
    public async Task<ResultadoEstoque> CalcularAsync(Guid auditorId, string? ate, CancellationToken ct)
    {
        ate = FechamentoService.Validar(ate, "ate");

        var lojas = await _db.Lojas
            .AsNoTracking()
            .Where(l => l.AuditorUsuarioId == auditorId)
            .Select(l => new { l.LojaId, l.RazaoSocial })
            .ToListAsync(ct);

        var nomes = lojas.ToDictionary(l => l.LojaId, l => l.RazaoSocial);
        var idsLojas = nomes.Keys.ToList();

        var lancamentosErp = await _erp.LerAsync(idsLojas, ct);

        ate ??= lancamentosErp.Count == 0
            ? throw new DomainException("Não há ERP guardado. Envie os arquivos de movimentação primeiro.")
            : lancamentosErp.Max(l => l.Competencia);

        // Estoque inicial: um por loja (o de data mais recente).
        var iniciais = await _db.EstoquesIniciais
            .AsNoTracking()
            .Where(e => idsLojas.Contains(e.LojaId))
            .Include(e => e.Itens)
            .ToListAsync(ct);

        if (iniciais.Count == 0)
            throw new DomainException("Não há estoque inicial guardado. Envie o estoque_inicial primeiro.");

        var saldos = iniciais
            .GroupBy(e => e.LojaId)
            .Select(g => g.OrderByDescending(e => e.DataReferencia).First())
            .SelectMany(e => e.Itens.Select(i => new SaldoInicialEstoque(e.LojaId, i.CodigoProduto, i.Quantidade)))
            .ToList();

        var produtos = (await _db.CatalogoProdutos
                .AsNoTracking()
                .Where(p => idsLojas.Contains(p.LojaId))
                .Select(p => new { p.LojaId, p.Codigo, p.Descricao, p.CustoReferencia })
                .ToListAsync(ct))
            .ToDictionary(
                p => (p.LojaId, p.Codigo),
                p => new ProdutoEstoque(p.Descricao, p.CustoReferencia));

        var notas = (await _db.NotasFiscaisRegistradas
                .AsNoTracking()
                .Where(n => n.AuditorUsuarioId == auditorId && idsLojas.Contains(n.LojaId))
                .Select(n => new
                {
                    n.Chave, n.LojaId, n.Competencia, n.Tipo, n.NaoAutorizada,
                    Itens = n.Itens.Select(i => new
                    {
                        i.CodigoProduto, i.QuantidadeEstoque, i.Quantidade
                    }).ToList()
                })
                .ToListAsync(ct))
            .Select(n => new NotaEstoque(
                n.Chave, n.LojaId, n.Competencia, n.Tipo, n.NaoAutorizada,
                n.Itens.Select(i => new ItemNotaEstoque(
                    i.CodigoProduto ?? string.Empty,
                    i.QuantidadeEstoque,
                    i.Quantidade,
                    i.QuantidadeEstoque is not null && i.QuantidadeEstoque != i.Quantidade)).ToList()))
            .ToList();

        var canceladas = (await _db.EventosFiscais
                .AsNoTracking()
                .Where(e => e.AuditorUsuarioId == auditorId && e.TipoEvento == EventoFiscalRegistro.Cancelamento)
                .Select(e => e.Chave)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var lancamentos = lancamentosErp
            .Select(l => new LancamentoEstoque(
                l.Id, l.Chave, l.LojaId, l.Competencia, l.Tipo, l.DataLancamento,
                l.Itens.Select(i => new ItemLancamentoEstoque(i.Produto, i.Quantidade)).ToList()))
            .ToList();

        return EstoqueCalculo.Calcular(ate!, saldos, notas, lancamentos, canceladas, produtos, nomes);
    }
}