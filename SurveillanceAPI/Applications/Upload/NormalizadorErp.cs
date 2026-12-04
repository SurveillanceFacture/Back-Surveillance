using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;

namespace SurveillanceAPI.Applications.Upload;

public sealed record ProdutoCatalogo(
    string Codigo, string Ean, string Ncm, string UnidadeEstoque, string UnidadeCompra, decimal Fator)
{
    public static ProdutoCatalogo De(ProdutoErpDto p) => new(
        p.Codigo.Trim(), p.Ean.Trim(), p.Ncm.Trim(), p.unidadeEstoque.Trim(),
        p.embalagemCompra.Unidade.Trim(), p.embalagemCompra.Fator);
}

public static class TiposPendencia
{
    public const string ProdutoNaoCadastrado = "ProdutoNaoCadastrado";
    public const string UnidadeSemFator = "UnidadeSemFator";
    public const string ProdutoErpNaoCadastrado = "ProdutoErpNaoCadastrado";
}

public sealed record PendenciaNormalizacao(string Tipo, int NumeroItem, string Ean, string Unidade, string CodigoProduto = "");

public sealed record ResultadoNormalizacao(
    NotaFiscalDto Nota, MovimentacaoErpDto Erp, IReadOnlyList<PendenciaNormalizacao> Pendencias);

public static class NormalizadorErp
{
    private const int CasasValorUnitario = 6;

    public static ResultadoNormalizacao Normalizar(
        NotaFiscalDto nota, MovimentacaoErpDto erp, IReadOnlyCollection<ProdutoCatalogo> catalogo,
        string? chaveParaPendenciasErp = null)
    {
        var porCodigo = IndexarUnicos(catalogo, p => p.Codigo);
        var porEan = IndexarUnicos(catalogo, p => p.Ean);
        var pendencias = new List<PendenciaNormalizacao>();

        var notaNormalizada = new NotaFiscalDto
        {
            ChaveAcesso = nota.ChaveAcesso,
            Modelo = nota.Modelo,
            NumeroNota = nota.NumeroNota,
            Serie = nota.Serie,
            DataEmissao = nota.DataEmissao,
            CnpjEmitente = nota.CnpjEmitente,
            NomeEmitente = nota.NomeEmitente,
            CnpjDestinatario = nota.CnpjDestinatario,
            ValorTotal = nota.ValorTotal,
            Itens = nota.Itens.Select(i => NormalizarItemDaNota(i, porEan, pendencias)).ToList()
        };

        var erpEnriquecido = new MovimentacaoErpDto
        {
            Loja = erp.Loja,
            Competencia = erp.Competencia,
            Sistema = erp.Sistema,
            Gerado_em = erp.Gerado_em,
            TotalMovimentacoes = erp.TotalMovimentacoes,
            Movimentacoes = erp.Movimentacoes
                .Select(l => EnriquecerLancamento(
                    l, porCodigo,
                    chaveParaPendenciasErp is not null
                    && ChaveDfe.Normalizar(l.Documento?.Chave) == chaveParaPendenciasErp
                        ? pendencias
                        : null))
                .ToList()
        };

        return new ResultadoNormalizacao(notaNormalizada, erpEnriquecido, pendencias);
    }

    private static ItemNotaFiscalDto NormalizarItemDaNota(
        ItemNotaFiscalDto item, Dictionary<string, ProdutoCatalogo> porEan, List<PendenciaNormalizacao> pendencias)
    {
        var ean = (item.Ean ?? string.Empty).Trim();
        var unidade = (item.Unidade ?? string.Empty).Trim();

        if (ean.Length == 0) return item;

        if (!porEan.TryGetValue(ean, out var produto))
        {
            pendencias.Add(new PendenciaNormalizacao(TiposPendencia.ProdutoNaoCadastrado, item.NumeroItem, ean, unidade));
            return item;
        }

        if (Igual(unidade, produto.UnidadeEstoque)) return item;

        if (Igual(unidade, produto.UnidadeCompra) && produto.Fator > 0)
        {
            return new ItemNotaFiscalDto
            {
                NumeroItem = item.NumeroItem,
                CodigoProduto = item.CodigoProduto,
                Ean = item.Ean!,
                NCM = item.NCM,
                CFOP = item.CFOP,
                Descricao = item.Descricao,
                Unidade = produto.UnidadeEstoque,
                Quantidade = item.Quantidade * produto.Fator,
                ValorUnitario = Math.Round(item.ValorUnitario / produto.Fator, CasasValorUnitario, MidpointRounding.AwayFromZero),
                ValorTotal = item.ValorTotal
            };
        }

        pendencias.Add(new PendenciaNormalizacao(TiposPendencia.UnidadeSemFator, item.NumeroItem, ean, unidade));
        return item;
    }

    private static LancamentoMovimentacaoDto EnriquecerLancamento(
        LancamentoMovimentacaoDto lancamento, Dictionary<string, ProdutoCatalogo> porCodigo,
        List<PendenciaNormalizacao>? coletor) =>
        new()
        {
            IdLancamento = lancamento.IdLancamento,
            Tipo = lancamento.Tipo,
            DataLancamento = lancamento.DataLancamento,
            Documento = lancamento.Documento,
            ParceiroCnpj = lancamento.ParceiroCnpj,
            Itens = lancamento.Itens.Select(i => EnriquecerItem(i, porCodigo, coletor)).ToList(),
            ValorTotal = lancamento.ValorTotal
        };

    private static ItemMovimentacaoErpDto EnriquecerItem(
        ItemMovimentacaoErpDto item, Dictionary<string, ProdutoCatalogo> porCodigo,
        List<PendenciaNormalizacao>? coletor)
    {
        if (item is null) return item!;

        var codigo = (item.CodigoProduto ?? string.Empty).Trim();
        if (!porCodigo.TryGetValue(codigo, out var produto))
        {
            if (coletor is not null && string.IsNullOrWhiteSpace(item.Ean))
                coletor.Add(new PendenciaNormalizacao(
                    TiposPendencia.ProdutoErpNaoCadastrado, 0, string.Empty, item.Unidade ?? string.Empty, codigo));

            return item;
        }

        return new ItemMovimentacaoErpDto
        {
            CodigoProduto = item.CodigoProduto!,
            Quantidade = item.Quantidade,
            Unidade = item.Unidade,
            ValorUnitario = item.ValorUnitario,
            ValorTotal = item.ValorTotal,
            Ean = string.IsNullOrWhiteSpace(item.Ean) ? produto.Ean : item.Ean,
            NCM = string.IsNullOrWhiteSpace(item.NCM) ? produto.Ncm : item.NCM
        };
    }

    private static Dictionary<string, ProdutoCatalogo> IndexarUnicos(
        IEnumerable<ProdutoCatalogo> catalogo, Func<ProdutoCatalogo, string> chave) =>
        catalogo
            .Where(p => !string.IsNullOrWhiteSpace(chave(p)))
            .GroupBy(chave, StringComparer.Ordinal)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    private static bool Igual(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}
