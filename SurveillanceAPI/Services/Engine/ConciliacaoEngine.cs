using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Impacto;

namespace SurveillanceAPI.Services.Engine;

public class ConciliacaoEngine
{
    public const string TipoItemSomenteNoErp = "ItemSomenteNoErp";

    private readonly IEnumerable<IConciliacaoRegra> _regras;
    private readonly CalculadoraImpactoService _calculadoraImpacto;

    public ConciliacaoEngine(IEnumerable<IConciliacaoRegra> regras, CalculadoraImpactoService calculadoraImpacto)
    {
        _regras = regras;
        _calculadoraImpacto = calculadoraImpacto;
    }

    public List<DivergenciasDto> Conciliar(long id, List<ItemNotaFiscalDto> itensXML, List<ItemMovimentacaoErpDto> itensERP)
    {
        var divergencias = new List<DivergenciasDto>();
        var indicesErpPareados = new HashSet<int>();

        AvaliarItensDoXml(id, itensXML, itensERP, indicesErpPareados, divergencias);
        AvaliarItensSomenteNoErp(id, itensERP, indicesErpPareados, divergencias);

        return _calculadoraImpacto.CalcularImpactos(divergencias, itensXML, itensERP);
    }

    private void AvaliarItensDoXml(
        long id,
        List<ItemNotaFiscalDto> itensXML,
        List<ItemMovimentacaoErpDto> itensERP,
        HashSet<int> indicesErpPareados,
        List<DivergenciasDto> divergencias)
    {
        foreach (var itemXml in itensXML)
        {
            var indiceErp = EncontrarIndiceErpDisponivel(itemXml, itensERP, indicesErpPareados);

            if (indiceErp < 0)
            {
                divergencias.Add(new DivergenciasDto
                {
                    ComparacaoId = id,
                    NumeroItem = itemXml.NumeroItem,
                    CodigoProduto = itemXml.CodigoProduto,
                    Ean = itemXml.Ean,
                    TipoDivergencia = "ItemNaoLancadoNoErp",
                    CampoComparado = "NumeroItem",
                    ValorXML = $"Presente em (Ean:{itemXml.Ean})",
                    ValorERP = "Não Encontrado",
                    Gravidade = "Alta",
                    Descricao = $"O item '{itemXml.Descricao}' (Ean:{itemXml.Ean}) consta na nota fiscal, mas não foi lançado no ERP.",
                    AcaoRecomendada = "Dar entrada manual no item no sistema ERP."
                });
                continue;
            }

            indicesErpPareados.Add(indiceErp);
            var itemErp = itensERP[indiceErp];

            foreach (var regra in _regras)
            {
                var divergencia = regra.Validar(id, itemXml, itemErp);
                if (divergencia != null)
                {
                    divergencias.Add(divergencia);
                }
            }
        }
    }

    private static int EncontrarIndiceErpDisponivel(
        ItemNotaFiscalDto itemXml,
        List<ItemMovimentacaoErpDto> itensERP,
        HashSet<int> indicesErpPareados)
    {
        if (ItemMatchHelper.TemEanValido(itemXml.Ean))
        {
            var eanXml = itemXml.Ean.Trim();
            for (int i = 0; i < itensERP.Count; i++)
            {
                if (indicesErpPareados.Contains(i)) continue;
                if (ItemMatchHelper.TemEanValido(itensERP[i].Ean) &&
                    string.Equals(itensERP[i].Ean.Trim(), eanXml, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        if (!string.IsNullOrWhiteSpace(itemXml.CodigoProduto))
        {
            var codXml = itemXml.CodigoProduto.Trim();
            for (int i = 0; i < itensERP.Count; i++)
            {
                if (indicesErpPareados.Contains(i)) continue;
                if (string.Equals(itensERP[i].CodigoProduto?.Trim(), codXml, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static void AvaliarItensSomenteNoErp(
        long id,
        List<ItemMovimentacaoErpDto> itensERP,
        HashSet<int> indicesErpPareados,
        List<DivergenciasDto> divergencias)
    {
        for (int i = 0; i < itensERP.Count; i++)
        {
            if (!indicesErpPareados.Contains(i))
            {
                var itemErp = itensERP[i];
                divergencias.Add(new DivergenciasDto
                {
                    ComparacaoId = id,
                    Ean = itemErp.Ean,
                    TipoDivergencia = TipoItemSomenteNoErp,
                    CampoComparado = "Ean",
                    ValorXML = "Não Encontrado",
                    ValorERP = $"Presente em (Ean:{itemErp.Ean})",
                    Gravidade = "Critica",
                    Descricao = $"O item (Ean:{itemErp.Ean}) consta no ERP, mas não possui nota fiscal válida correspondente (possível venda cancelada).",
                    AcaoRecomendada = "Conferir status da nota e estornar a movimentação no ERP."
                });
            }
        }
    }
}