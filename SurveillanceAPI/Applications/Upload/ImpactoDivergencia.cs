using System.Globalization;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Services.Engine;

namespace SurveillanceAPI.Applications.Upload;


public static class ImpactoDivergencia
{
    public static decimal Arredondar(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    
    public static decimal? Ler(string? texto) =>
        decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var valor)
            ? valor
            : null;

    
    public static AnaliseDocumento Preencher(
        AnaliseDocumento analise, NotaFiscalDto notaNormalizada, LancamentoMovimentacaoDto? lancamento)
    {
        var preenchidas = analise.Divergencias
            .Select(a => a.ImpactoFinanceiro is not null
                ? a
                : a with
                {
                    ImpactoFinanceiro = CalcularFinanceiro(a, notaNormalizada, lancamento),
                    ImpactoUnidades = CalcularUnidades(a, notaNormalizada, lancamento)
                })
            .ToList();

        return new AnaliseDocumento(preenchidas, analise.Planos);
    }

    private static decimal? CalcularFinanceiro(
        DivergenciaAnalisada a, NotaFiscalDto nota, LancamentoMovimentacaoDto? lancamento)
    {
        var d = a.Divergencia;
        var item = ItemDaNota(nota, d.NumeroItem);

        if (d.TipoDivergencia == "ItemNaoLancadoNoErp")
            return item is null ? null : Arredondar(item.ValorTotal);

        if (d.TipoDivergencia == ConciliacaoEngine.TipoItemSomenteNoErp)
        {
            var itemErp = ItemDoErp(lancamento, d.Ean, d.CodigoProduto);
            return itemErp is null ? null : Arredondar(itemErp.ValorTotal);
        }
        
        if (d.CampoComparado == "NCM")
            return item is null ? null : Arredondar(item.ValorTotal);
        var xml = Ler(d.ValorXML);
        var erp = Ler(d.ValorERP);
        if (xml is null || erp is null || item is null) return null;

        var diferenca = Math.Abs(xml.Value - erp.Value);

        return d.CampoComparado switch
        {
            "Quantidade" => Arredondar(diferenca * item.ValorUnitario),
            "ValorUnitario" => Arredondar(diferenca * item.Quantidade),
            _ => null
        };
    }

    private static decimal? CalcularUnidades(
        DivergenciaAnalisada a, NotaFiscalDto nota, LancamentoMovimentacaoDto? lancamento)
    {
        var d = a.Divergencia;

        if (d.TipoDivergencia == "ItemNaoLancadoNoErp")
            return ItemDaNota(nota, d.NumeroItem)?.Quantidade;

        if (d.TipoDivergencia == ConciliacaoEngine.TipoItemSomenteNoErp)
            return ItemDoErp(lancamento, d.Ean, d.CodigoProduto)?.Quantidade;

        if (d.CampoComparado != "Quantidade") return null;

        var xml = Ler(d.ValorXML);
        var erp = Ler(d.ValorERP);
        return xml is null || erp is null ? null : Math.Abs(xml.Value - erp.Value);
    }

    private static Dto.ApiUpload.XML.ItemNotaFiscalDto? ItemDaNota(NotaFiscalDto nota, int? numeroItem) =>
        numeroItem is { } n ? nota.Itens.FirstOrDefault(i => i.NumeroItem == n) : null;

    private static ItemMovimentacaoErpDto? ItemDoErp(LancamentoMovimentacaoDto? lancamento, string? ean, string? codigo)
    {
        if (lancamento is null) return null;

        var e = (ean ?? string.Empty).Trim();
        var c = (codigo ?? string.Empty).Trim();

        return lancamento.Itens.FirstOrDefault(i => e.Length > 0 && i.Ean == e)
               ?? lancamento.Itens.FirstOrDefault(i => c.Length > 0 && i.CodigoProduto == c);
    }
}