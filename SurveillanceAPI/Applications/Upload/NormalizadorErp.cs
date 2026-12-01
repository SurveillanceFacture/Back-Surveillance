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
}

public sealed record PendenciaNormalizacao(string Tipo, int NumeroItem, string Ean, string Unidade);

public sealed record ResultadoNormalizacao(
    NotaFiscalDto Nota, MovimentacaoErpDto Erp, IReadOnlyList<PendenciaNormalizacao> Pendencias);

// Põe nota e ERP na mesma "língua" antes do motor comparar:
//  1. itens do ERP ganham EAN e NCM do catálogo (o lançamento só traz codigo_produto);
//  2. itens da nota em unidade de compra (CX) são convertidos para a unidade do estoque (UN) pelo fator.
// Nunca altera os objetos recebidos: devolve cópias.
public static class NormalizadorErp
{
    // O ERP grava preço com 2 casas; 4 mantém precisão suficiente sem criar dízimas longas.
    private const int CasasValorUnitario = 4;

    public static ResultadoNormalizacao Normalizar(
        NotaFiscalDto nota, MovimentacaoErpDto erp, IReadOnlyCollection<ProdutoCatalogo> catalogo)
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
            Movimentacoes = erp.Movimentacoes.Select(l => EnriquecerLancamento(l, porCodigo)).ToList()
        };

        return new ResultadoNormalizacao(notaNormalizada, erpEnriquecido, pendencias);
    }

    private static ItemNotaFiscalDto NormalizarItemDaNota(
        ItemNotaFiscalDto item, Dictionary<string, ProdutoCatalogo> porEan, List<PendenciaNormalizacao> pendencias)
    {
        var ean = (item.Ean ?? string.Empty).Trim();
        var unidade = (item.Unidade ?? string.Empty).Trim();

        if (ean.Length == 0 || !porEan.TryGetValue(ean, out var produto))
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
                Ean = item.Ean,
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
        LancamentoMovimentacaoDto lancamento, Dictionary<string, ProdutoCatalogo> porCodigo) =>
        new()
        {
            IdLancamento = lancamento.IdLancamento,
            Tipo = lancamento.Tipo,
            DataLancamento = lancamento.DataLancamento,
            Documento = lancamento.Documento,
            ParceiroCnpj = lancamento.ParceiroCnpj,
            Itens = lancamento.Itens.Select(i => EnriquecerItem(i, porCodigo)).ToList()
        };

    private static ItemMovimentacaoErpDto EnriquecerItem(
        ItemMovimentacaoErpDto item, Dictionary<string, ProdutoCatalogo> porCodigo)
    {
        if (item is null || !porCodigo.TryGetValue((item.CodigoProduto ?? string.Empty).Trim(), out var produto))
            return item!;

        return new ItemMovimentacaoErpDto
        {
            CodigoProduto = item.CodigoProduto,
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
