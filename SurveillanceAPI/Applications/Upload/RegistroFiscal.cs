using System.Globalization;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;

namespace SurveillanceAPI.Applications.Upload;

// Transforma a nota lida do XML no fato fiscal guardado. Puro (sem banco): fácil de testar.
public static class RegistroFiscal
{
    public static TipoNotaFiscal Tipo(NotaFiscalDto nota) =>
        nota.Modelo == 65 ? TipoNotaFiscal.Venda : TipoNotaFiscal.Compra;

    // Mês de emissão no fuso do próprio XML: 31/07 23:30 -03:00 continua julho (em UTC já seria agosto).
    public static string Competencia(DateTimeOffset emissao) =>
        emissao.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static Dictionary<string, ProdutoCatalogo> PorEan(IEnumerable<ProdutoCatalogo> catalogo) =>
        catalogo
            .Where(p => p.Ean.Length > 0)
            .GroupBy(p => p.Ean, StringComparer.Ordinal)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal);

    // Quantidade em UN: unidade da nota igual à de estoque vale como está; igual à de compra multiplica pelo fator.
    public static (decimal? Quantidade, string? Codigo) QuantidadeEstoque(
        ItemNotaFiscalDto item, IReadOnlyDictionary<string, ProdutoCatalogo> porEan)
    {
        var ean = (item.Ean ?? string.Empty).Trim();
        if (ean.Length == 0 || !porEan.TryGetValue(ean, out var produto))
            return (null, null);

        var unidade = (item.Unidade ?? string.Empty).Trim().ToUpperInvariant();

        if (unidade == produto.UnidadeEstoque.Trim().ToUpperInvariant())
            return (item.Quantidade, produto.Codigo);

        if (produto.UnidadeCompra.Length > 0
            && unidade == produto.UnidadeCompra.Trim().ToUpperInvariant()
            && produto.Fator > 0)
            return (item.Quantidade * produto.Fator, produto.Codigo);

        return (null, produto.Codigo);
    }

    public static NotaFiscalRegistro Montar(
        NotaFiscalDto nota, Guid lojaId, Guid auditorId, string hashXml, int copias,
        IReadOnlyDictionary<string, ProdutoCatalogo> porEan, DateTime agora)
    {
        var registro = new NotaFiscalRegistro(
            lojaId, auditorId, ChaveDfe.Normalizar(nota.ChaveAcesso), nota.Modelo ?? 55, Tipo(nota),
            nota.NumeroNota, nota.Serie, nota.DataEmissao.DateTime, Competencia(nota.DataEmissao),
            Loja.NormalizarCnpj(nota.CnpjEmitente), nota.NomeEmitente,
            string.IsNullOrWhiteSpace(nota.CnpjDestinatario) ? null : Loja.NormalizarCnpj(nota.CnpjDestinatario),
            nota.ValorTotal, nota.StatusProtocolo, nota.NaoAutorizada, nota.ChaveInvalida,
            hashXml, copias, agora);

        foreach (var i in nota.Itens)
        {
            var (qtdEstoque, codigo) = QuantidadeEstoque(i, porEan);
            registro.AdicionarItem(new NotaFiscalItemRegistro(
                i.NumeroItem, i.Ean, i.CodigoProduto, codigo, i.CFOP, i.NCM, i.Unidade,
                i.Quantidade, i.ValorUnitario, i.ValorTotal, qtdEstoque));
        }

        return registro;
    }
}