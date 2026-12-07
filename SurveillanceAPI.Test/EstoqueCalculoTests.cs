using SurveillanceAPI.Applications.Estoque;
using SurveillanceAPI.Domains;
using Xunit;

namespace SurveillanceAPI.Test;

public class EstoqueCalculoTests
{
    private static readonly Guid Loja = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Dictionary<Guid, string> Nomes = new() { [Loja] = "L01" };

    private static readonly Dictionary<(Guid LojaId, string Produto), ProdutoEstoque> Produtos = new()
    {
        [(Loja, "X")] = new ProdutoEstoque("Produto X", 10m),
        [(Loja, "Y")] = new ProdutoEstoque("Produto Y", 4m)
    };

    private static ItemNotaEstoque Item(string produto, decimal qtdUn, decimal? nominal = null, bool caixa = false) =>
        new(produto, qtdUn, nominal ?? qtdUn, caixa);

    private static NotaEstoque Nota(
        string chave, TipoNotaFiscal tipo, ItemNotaEstoque item, string comp = "2026-07", bool naoAut = false) =>
        new(chave, Loja, comp, tipo, naoAut, new[] { item });

    private static LancamentoEstoque Lanc(
        string id, string chave, TipoNotaFiscal tipo, string produto, decimal qtd, int dia = 10, string comp = "2026-07") =>
        new(id, chave, Loja, comp, tipo, new DateTimeOffset(2026, 7, dia, 9, 0, 0, TimeSpan.Zero),
            new[] { new ItemLancamentoEstoque(produto, qtd) });

    private static ResultadoEstoque Cenario(string ate = "2026-09")
    {
        var saldos = new[] { new SaldoInicialEstoque(Loja, "X", 100m) };

        var notas = new[]
        {
            Nota("N1", TipoNotaFiscal.Compra, Item("X", 60m, nominal: 10m, caixa: true)), // 10 caixas de 6
            Nota("N2", TipoNotaFiscal.Venda, Item("X", 5m)),
            Nota("N3", TipoNotaFiscal.Venda, Item("X", 3m)),                              // cancelada
            Nota("N4", TipoNotaFiscal.Compra, Item("X", 20m)),                            // sem lançamento
        };

        var lancamentos = new[]
        {
            Lanc("L1", "N1", TipoNotaFiscal.Compra, "X", 10m),    // caixa lançada como unidade
            Lanc("L2", "N2", TipoNotaFiscal.Venda, "X", 5m, dia: 1),
            Lanc("L2b", "N2", TipoNotaFiscal.Venda, "X", 5m, dia: 2), // lançada duas vezes
            Lanc("L3", "N3", TipoNotaFiscal.Venda, "X", 3m),
            Lanc("LG", "FANTASMA", TipoNotaFiscal.Compra, "X", 7m),
        };

        return EstoqueCalculo.Calcular(
            ate, saldos, notas, lancamentos, new HashSet<string> { "N3" }, Produtos, Nomes);
    }

    [Fact]
    public void Estoque_pelas_notas_e_no_erp_e_a_diferenca_e_explicada_por_causa()
    {
        var x = Cenario().Linhas.Single(l => l.Produto == "X");

        Assert.Equal(100m, x.Inicial);
        Assert.Equal(80m, x.EntradasNotas);
        Assert.Equal(5m, x.SaidasNotas);
        Assert.Equal(175m, x.FinalPelasNotas);

        Assert.Equal(17m, x.EntradasErp);
        Assert.Equal(13m, x.SaidasErp);
        Assert.Equal(104m, x.FinalNoErp);

        Assert.Equal(-71m, x.Diferenca);
        Assert.Equal(-710m, x.ValorDiferenca);
        Assert.Equal(0m, x.NaoExplicado);
    }

    [Fact]
    public void Cada_causa_tem_o_seu_efeito_em_unidades_e_reais()
    {
        var causas = Cenario().Linhas.Single(l => l.Produto == "X")
            .Causas.ToDictionary(c => c.Causa);

        Assert.Equal(-50m, causas[CausaEstoque.UnidadeNaoConvertida].Unidades);
        Assert.Equal(-5m, causas[CausaEstoque.LancamentoDuplicado].Unidades);
        Assert.Equal(-3m, causas[CausaEstoque.NotaInvalidaLancada].Unidades);
        Assert.Equal(-20m, causas[CausaEstoque.NotaSemLancamento].Unidades);
        Assert.Equal(7m, causas[CausaEstoque.LancamentoSemNota].Unidades);
        Assert.Equal(-500m, causas[CausaEstoque.UnidadeNaoConvertida].Valor);
        Assert.False(causas.ContainsKey(CausaEstoque.QuantidadeDiferente));
    }

    [Fact]
    public void Estoque_negativo_e_sinalizado_em_cada_lado()
    {
        var saldos = new[] { new SaldoInicialEstoque(Loja, "Y", 2m) };
        var notas = new[] { Nota("V", TipoNotaFiscal.Venda, Item("Y", 5m)) };
        var lancamentos = new[] { Lanc("LV", "V", TipoNotaFiscal.Venda, "Y", 5m) };

        var y = EstoqueCalculo.Calcular(
                "2026-09", saldos, notas, lancamentos, new HashSet<string>(), Produtos, Nomes)
            .Linhas.Single();

        Assert.Equal(-3m, y.FinalPelasNotas);
        Assert.Equal(-3m, y.FinalNoErp);
        Assert.True(y.NegativoPelasNotas);
        Assert.True(y.NegativoNoErp);
        Assert.Equal(0m, y.Diferenca);
    }

    [Fact]
    public void Quantidade_diferente_sem_caixa_vira_causa_propria()
    {
        var saldos = new[] { new SaldoInicialEstoque(Loja, "X", 10m) };
        var notas = new[] { Nota("C", TipoNotaFiscal.Compra, Item("X", 8m)) };
        var lancamentos = new[] { Lanc("LC", "C", TipoNotaFiscal.Compra, "X", 6m) };

        var x = EstoqueCalculo.Calcular(
                "2026-09", saldos, notas, lancamentos, new HashSet<string>(), Produtos, Nomes)
            .Linhas.Single();

        var causa = Assert.Single(x.Causas);
        Assert.Equal(CausaEstoque.QuantidadeDiferente, causa.Causa);
        Assert.Equal(-2m, causa.Unidades);
        Assert.Equal(0m, x.NaoExplicado);
    }

    [Fact]
    public void Lancamento_depois_do_limite_nao_entra_no_estoque()
    {
        var r = Cenario(ate: "2026-06");

        // Nada de julho entra: só o saldo inicial, igual nos dois lados.
        var x = r.Linhas.Single(l => l.Produto == "X");
        Assert.Equal(100m, x.FinalPelasNotas);
        Assert.Equal(100m, x.FinalNoErp);
        Assert.Equal(0m, x.Diferenca);
    }

    [Fact]
    public void Resumos_somam_por_loja_e_por_causa()
    {
        var r = Cenario();

        var loja = Assert.Single(r.PorLoja);
        Assert.Equal(1, loja.ComDiferenca);
        Assert.Equal(710m, loja.ValorEmModulo);

        Assert.Equal(5, r.PorCausa.Count);
        Assert.Equal(0m, r.MaiorNaoExplicado);
    }

    [Fact]
    public void Item_sem_conversao_de_unidade_e_contado_e_nao_entra_na_conta()
    {
        var saldos = new[] { new SaldoInicialEstoque(Loja, "X", 10m) };
        var item = new ItemNotaEstoque("X", null, 3m, false);
        var notas = new[] { new NotaEstoque("S", Loja, "2026-07", TipoNotaFiscal.Venda, false, new[] { item }) };

        var r = EstoqueCalculo.Calcular(
            "2026-09", saldos, notas, Array.Empty<LancamentoEstoque>(), new HashSet<string>(), Produtos, Nomes);

        Assert.Equal(1, r.ItensSemConversaoDeUnidade);
        Assert.Equal(10m, r.Linhas.Single().FinalPelasNotas);
    }
}