using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;

namespace SurveillanceAPI.Services.Engine;

public static class ItemMatchHelper
{
    public static bool TemEanValido(string? ean) =>
        !string.IsNullOrWhiteSpace(ean) &&
        !ean.Trim().Equals("SEM GTIN", StringComparison.OrdinalIgnoreCase);

    public static ItemMovimentacaoErpDto? EncontrarCorrespondenteErp(
        ItemNotaFiscalDto itemXml,
        IEnumerable<ItemMovimentacaoErpDto> itensErp)
    {
        if (TemEanValido(itemXml.Ean))
        {
            var eanXml = itemXml.Ean.Trim();
            return itensErp.FirstOrDefault(erp =>
                TemEanValido(erp.Ean) &&
                string.Equals(erp.Ean.Trim(), eanXml, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(itemXml.CodigoProduto))
        {
            var codXml = itemXml.CodigoProduto.Trim();
            return itensErp.FirstOrDefault(erp =>
                string.Equals(erp.CodigoProduto?.Trim(), codXml, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    public static bool ExisteNoXml(
        ItemMovimentacaoErpDto itemErp,
        IEnumerable<ItemNotaFiscalDto> itensXml)
    {
        if (TemEanValido(itemErp.Ean))
        {
            var eanErp = itemErp.Ean.Trim();
            return itensXml.Any(xml =>
                TemEanValido(xml.Ean) &&
                string.Equals(xml.Ean.Trim(), eanErp, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(itemErp.CodigoProduto))
        {
            var codErp = itemErp.CodigoProduto.Trim();
            return itensXml.Any(xml =>
                string.Equals(xml.CodigoProduto?.Trim(), codErp, StringComparison.OrdinalIgnoreCase));
        }

        return false;
    }
}
