using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Domains;
using Xunit;

namespace SurveillanceAPI.Test;

public class FechamentoCalculoTests
{
    private static readonly Guid Loja = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Dictionary<Guid, string> Nomes = new() { [Loja] = "L01" };

    private static NotaFechamento Nota(
        string chave, string comp, decimal valor, int copias = 1, bool naoAut = false,
        TipoNotaFiscal tipo = TipoNotaFiscal.Venda) =>
        new(chave, Loja, comp, tipo, 1, new DateTime(2026, 7, 10), valor, copias, naoAut);

    private static LancamentoFechamento Lanc(
        string id, string chave, string comp, decimal valor, int dia = 10,
        TipoNotaFiscal tipo = TipoNotaFiscal.Venda) =>
        new(id, chave, Loja, comp, tipo, new DateTimeOffset(2026, 7, dia, 9, 0, 0, TimeSpan.Zero), valor);

    private static ResultadoFechamento Cenario(string? inicio = null, string? fim = null)
    {
        var notas = new[]
        {
            Nota("A", "2026-07", 100m, copias: 2),   // lançada, mas o XML veio duas vezes
            Nota("B", "2026-07", 50m),               // cancelada e mesmo assim lançada
            Nota("C", "2026-07", 30m),               // sem lançamento
            Nota("D", "2026-07", 20m),               // lançada só em agosto
            Nota("E", "2026-08", 40m),               // lançada por 45
            Nota("F", "2026-08", 10m),               // lançada duas vezes
        };

        var lancamentos = new[]
        {
            Lanc("LA", "A", "2026-07", 100m),
            Lanc("LB", "B", "2026-07", 50m),
            Lanc("LD", "D", "2026-08", 20m),
            Lanc("LE", "E", "2026-08", 45m),
            Lanc("LF1", "F", "2026-08", 10m, dia: 1),
            Lanc("LF2", "F", "2026-08", 10m, dia: 2),
            Lanc("LG", "X", "2026-08", 70m),         // sem nota nenhuma
        };

        return FechamentoCalculo.Calcular(
            notas, lancamentos, new HashSet<string> { "B" }, Nomes, inicio, fim);
    }

    [Fact]
    public void Ponte_fecha_com_resto_zero_em_todas_as_linhas()
    {
        var r = Cenario();

        Assert.Equal(2, r.Linhas.Count);
        Assert.All(r.Linhas, l => Assert.Equal(0m, l.NaoExplicado));
        Assert.Equal(0m, r.MaiorNaoExplicado);
    }

    [Fact]
    public void Julho_separa_cada_causa()
    {
        var j = Cenario().Linhas.Single(l => l.Competencia == "2026-07");

        Assert.Equal(300m, j.XmlBruto);
        Assert.Equal(100m, j.Copias);
        Assert.Equal(50m, j.Canceladas);
        Assert.Equal(150m, j.XmlLiquido);
        Assert.Equal(30m, j.SemLancamento);
        Assert.Equal(-20m, j.LancadasEmOutroMes);
        Assert.Equal(100m, j.ErpEsperado);

        Assert.Equal(150m, j.ErpBruto);
        Assert.Equal(50m, j.CanceladasLancadas);
        Assert.Equal(100m, j.ErpLiquido);
    }

    [Fact]
    public void Agosto_tem_duplicado_fantasma_e_diferenca_de_valor()
    {
        var a = Cenario().Linhas.Single(l => l.Competencia == "2026-08");

        Assert.Equal(20m, a.LancadasEmOutroMes);
        Assert.Equal(5m, a.DiferencaDeValor);
        Assert.Equal(75m, a.ErpEsperado);

        Assert.Equal(155m, a.ErpBruto);
        Assert.Equal(10m, a.LancamentosDuplicados);
        Assert.Equal(70m, a.LancamentosSemNota);
        Assert.Equal(75m, a.ErpLiquido);
    }

    [Fact]
    public void Total_do_periodo_soma_as_linhas_e_o_deslocamento_se_anula()
    {
        var t = Cenario().TotaisPorTipo.Single();

        Assert.Equal("Venda", t.Tipo);
        Assert.Equal(350m, t.XmlBruto);
        Assert.Equal(200m, t.XmlLiquido);
        Assert.Equal(0m, t.LancadasEmOutroMes);
        Assert.Equal(175m, t.ErpEsperado);
        Assert.Equal(175m, t.ErpLiquido);
        Assert.Equal(0m, t.NaoExplicado);
    }

    [Fact]
    public void Listas_dizem_onde_esta_cada_problema()
    {
        var r = Cenario();

        var fantasma = Assert.Single(r.LancamentosSemNota);
        Assert.Equal("LG", fantasma.IdLancamento);
        Assert.Equal(70m, fantasma.Valor);

        var semLancamento = Assert.Single(r.NotasSemLancamento);
        Assert.Equal("C", semLancamento.Chave);
        Assert.Equal(30m, semLancamento.Valor);

        var deslocada = Assert.Single(r.LancadasEmOutroMes);
        Assert.Equal("D", deslocada.Chave);
        Assert.Equal("2026-07", deslocada.CompetenciaDaNota);
        Assert.Equal("2026-08", deslocada.CompetenciaDoLancamento);
    }

    [Fact]
    public void Filtro_de_periodo_limita_linhas_e_listas()
    {
        var r = Cenario(inicio: "2026-08", fim: "2026-08");

        Assert.Equal("2026-08", Assert.Single(r.Linhas).Competencia);
        Assert.Empty(r.NotasSemLancamento);   // a nota C é de julho
        Assert.Single(r.LancamentosSemNota);  // o lançamento LG é de agosto
    }

    [Fact]
    public void Primeiro_lancamento_vale_e_o_resto_e_excesso_mesmo_fora_de_ordem()
    {
        var notas = new[] { Nota("F", "2026-08", 10m) };
        var lancamentos = new[]
        {
            Lanc("L2", "F", "2026-08", 10m, dia: 5),
            Lanc("L1", "F", "2026-08", 10m, dia: 1)
        };

        var l = FechamentoCalculo.Calcular(notas, lancamentos, new HashSet<string>(), Nomes)
            .Linhas.Single();

        Assert.Equal(10m, l.LancamentosDuplicados);
        Assert.Equal(0m, l.DiferencaDeValor);
        Assert.Equal(0m, l.NaoExplicado);
    }

    [Fact]
    public void Compra_e_venda_ficam_em_linhas_separadas()
    {
        var notas = new[]
        {
            Nota("V", "2026-07", 10m),
            Nota("C", "2026-07", 99m, tipo: TipoNotaFiscal.Compra)
        };
        var lancamentos = new[]
        {
            Lanc("LV", "V", "2026-07", 10m),
            Lanc("LC", "C", "2026-07", 99m, tipo: TipoNotaFiscal.Compra)
        };

        var r = FechamentoCalculo.Calcular(notas, lancamentos, new HashSet<string>(), Nomes);

        Assert.Equal(2, r.Linhas.Count);
        Assert.Equal(2, r.TotaisPorTipo.Count);
        Assert.Equal(10m, r.TotaisPorTipo.Single(t => t.Tipo == "Venda").XmlLiquido);
        Assert.Equal(99m, r.TotaisPorTipo.Single(t => t.Tipo == "Compra").XmlLiquido);
    }

    [Fact]
    public void Nota_nao_autorizada_sai_da_verdade_fiscal_e_lancada_vira_excesso_do_erp()
    {
        var notas = new[] { Nota("N", "2026-07", 40m, naoAut: true), Nota("OK", "2026-07", 10m) };
        var lancamentos = new[] { Lanc("LN", "N", "2026-07", 40m), Lanc("LOK", "OK", "2026-07", 10m) };

        var r = FechamentoCalculo.Calcular(notas, lancamentos, new HashSet<string>(), Nomes);
        var l = r.Linhas.Single();

        Assert.Equal(40m, l.NaoAutorizadas);
        Assert.Equal(10m, l.XmlLiquido);
        Assert.Equal(40m, l.NaoAutorizadasLancadas);
        Assert.Equal(10m, l.ErpLiquido);
        Assert.Equal(0m, l.NaoExplicado);
        Assert.Empty(r.NotasSemLancamento);
    }
}