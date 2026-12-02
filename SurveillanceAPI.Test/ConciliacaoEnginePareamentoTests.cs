using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Engine;
using SurveillanceAPI.Services.Impacto;
using SurveillanceAPI.Services.Regras;
using Xunit;

namespace SurveillanceAPI.Test;

public class ConciliacaoEnginePareamentoTests
{
    private static ConciliacaoEngine Motor() =>
        new(new IConciliacaoRegra[] { new ValorUnitarioRegra(), new QuantidadeRegra(), new NcmRegra() }, new CalculadoraImpactoService());

    private static ItemNotaFiscalDto X(string ean, decimal vu = 10m, int n = 1) =>
        new() { NumeroItem = n, Ean = ean, NCM = "22021000", Quantidade = 1m, ValorUnitario = vu, ValorTotal = vu };

    private static ItemMovimentacaoErpDto E(string ean, decimal vu = 10m) =>
        new() { Ean = ean, NCM = "22021000", Quantidade = 1m, ValorUnitario = vu, ValorTotal = vu };

    [Fact]
    public void Ean_repetido_pareia_em_ordem_e_nao_sempre_com_o_primeiro()
    {
        // 2º item do XML (vu 20) deve casar com o 2º do ERP (vu 20); antes casava com o 1º (vu 10) e gerava falso positivo.
        var r = Motor().Conciliar(1L,
            new() { X("7891000100103", 10m, 1), X("7891000100103", 20m, 2) },
            new() { E("7891000100103", 10m), E("7891000100103", 20m) });

        Assert.Empty(r);
    }

    [Fact]
    public void Item_do_xml_a_mais_com_mesmo_ean_vira_nao_lancado()
    {
        var r = Motor().Conciliar(1L,
            new() { X("7891000100103", 10m, 1), X("7891000100103", 10m, 2) },
            new() { E("7891000100103", 10m) });

        var d = Assert.Single(r);
        Assert.Equal("ItemNaoLancadoNoErp", d.TipoDivergencia);
        Assert.Equal(2, d.NumeroItem);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ean_vazio_nunca_pareia_com_ean_vazio_do_erp(string ean)
    {
        var r = Motor().Conciliar(1L, new() { X(ean) }, new() { E(ean) });

        // Sem EAN não dá para parear: o item da nota fica "não lançado" e o do ERP fica "só no ERP".
        Assert.Equal(2, r.Count);
        Assert.Contains(r, d => d.TipoDivergencia == "ItemNaoLancadoNoErp");
        Assert.Contains(r, d => d.TipoDivergencia == "ItemSomenteNoErp");
    }

    [Fact]
    public void Espacos_ao_redor_do_ean_sao_ignorados()
    {
        var r = Motor().Conciliar(1L, new() { X("7891000100103") }, new() { E(" 7891000100103 ") });

        Assert.Empty(r);
    }

    [Fact]
    public void Item_so_no_erp_vira_divergencia_item_so_no_erp()
    {
        var r = Motor().Conciliar(1L,
            new() { X("7891000100103") },
            new() { E("7891000100103"), E("7891000200205") });

        var d = Assert.Single(r);
        Assert.Equal("ItemSomenteNoErp", d.TipoDivergencia);
        Assert.Equal("7891000200205", d.Ean);
        Assert.Null(d.NumeroItem);
    }

    [Fact]
    public void Item_do_erp_ja_pareado_nao_gera_divergencia_extra()
    {
        var r = Motor().Conciliar(1L, new() { X("7891000100103") }, new() { E("7891000100103") });

        Assert.Empty(r);
    }

    [Fact]
    public void Divergencia_de_valor_continua_sendo_detectada()
    {
        var r = Motor().Conciliar(1L, new() { X("7891000100103", 12m) }, new() { E("7891000100103", 10m) });

        Assert.Equal("ValorUnitario", Assert.Single(r).CampoComparado);
    }
}
