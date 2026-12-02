using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Services.Engine;

namespace SurveillanceAPI.Services.Impacto
{
    public class CalculadoraImpactoService
    {
        public List<DivergenciasDto> CalcularImpactos(
            List<DivergenciasDto> divergencias,
            List<ItemNotaFiscalDto> itensXML,
            List<ItemMovimentacaoErpDto> itensERP)
        {
            if (divergencias is null || divergencias.Count == 0)
                return divergencias ?? [];

            var listaXml = itensXML ?? [];
            var listaErp = itensERP ?? [];

            foreach (var divergencia in divergencias)
            {
                var itemXml = BuscarItemXml(divergencia, listaXml);
                var itemErp = BuscarItemErp(divergencia, listaErp);

                var valorBruto = CalcularValor(divergencia, itemXml, itemErp);
                divergencia.ImpactoFinanceiro = Math.Round(valorBruto, 2, MidpointRounding.AwayFromZero);
            }

            return divergencias;
        }

        private static ItemNotaFiscalDto? BuscarItemXml(DivergenciasDto div, List<ItemNotaFiscalDto> listaXml)
        {
            if (ItemMatchHelper.TemEanValido(div.Ean))
                return listaXml.FirstOrDefault(x => string.Equals(x.Ean?.Trim(), div.Ean.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(div.CodigoProduto))
                return listaXml.FirstOrDefault(x => string.Equals(x.CodigoProduto?.Trim(), div.CodigoProduto.Trim(), StringComparison.OrdinalIgnoreCase));

            return null;
        }

        private static ItemMovimentacaoErpDto? BuscarItemErp(DivergenciasDto div, List<ItemMovimentacaoErpDto> listaErp)
        {
            if (ItemMatchHelper.TemEanValido(div.Ean))
                return listaErp.FirstOrDefault(e => string.Equals(e.Ean?.Trim(), div.Ean.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(div.CodigoProduto))
                return listaErp.FirstOrDefault(e => string.Equals(e.CodigoProduto?.Trim(), div.CodigoProduto.Trim(), StringComparison.OrdinalIgnoreCase));

            return null;
        }

        private static decimal CalcularValor(
            DivergenciasDto divergencia,
            ItemNotaFiscalDto? itemXml,
            ItemMovimentacaoErpDto? itemErp)
        {
            if (divergencia.TipoDivergencia == "ItemNaoLancadoNoErp" && itemXml != null)
                return Math.Abs(itemXml.Quantidade * itemXml.ValorUnitario);

            if (divergencia.TipoDivergencia == "ItemSemNotaFiscal" && itemErp != null)
                return Math.Abs(itemErp.Quantidade * itemErp.ValorUnitario);

            if (itemXml == null || itemErp == null)
                return 0m;

            return divergencia.CampoComparado switch
            {
                "ValorUnitario" => Math.Abs(itemXml.ValorUnitario - itemErp.ValorUnitario) * itemXml.Quantidade,

                "Quantidade" => Math.Abs(itemXml.Quantidade - itemErp.Quantidade) * itemXml.ValorUnitario,

                "NCM" or "CFOP" => Math.Abs(itemXml.Quantidade * itemXml.ValorUnitario),

                "Unidade" or "CodigoProduto" => 0m,

                _ => 0m
            };
        }
    }
}