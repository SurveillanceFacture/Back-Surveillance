using SurveillanceAPI.Applications.Ranking;
using Xunit;

namespace SurveillanceAPI.Test;

public class RankingCalculoTests
{
    private static readonly Guid L1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid L2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Dictionary<Guid, string> Nomes = new() { [L1] = "L01", [L2] = "L02" };

    private static ProblemaRanking P(
        string tipo, Guid loja, string comp, decimal valor,
        string? cnpj = null, string? nome = null, bool exposicao = false) =>
        new(tipo, loja, comp, cnpj, nome, valor, exposicao);

    private static ResultadoRanking Cenario(string? inicio = null, string? fim = null) =>
        RankingCalculo.Calcular(new[]
        {
            P("NotaSemLancamento", L1, "2026-07", 100m, "111", "Forn A"),
            P("ValorUnitarioDiferente", L1, "2026-08", 40m, "111", "Forn A"),
            P("LancamentoSemNota", L2, "2026-08", 70m, "222", "Forn B"),
            P("LancamentoDuplicado", L2, "2026-08", 30m),                 // venda: sem fornecedor
            P("NcmDiferente", L1, "2026-09", 500m, "222", "Forn B", exposicao: true),
        }, Nomes, inicio, fim);

    [Fact]
    public void Todas_as_visoes_somam_o_mesmo_total()
    {
        var r = Cenario();

        Assert.Equal(5, r.TotalOcorrencias);
        Assert.Equal(240m, r.TotalEmPerda);
        Assert.Equal(500m, r.TotalEmExposicao);

        foreach (var visao in new[] { r.PorLoja, r.PorMes, r.PorFornecedor, r.PorTipo })
        {
            Assert.Equal(240m, visao.Sum(i => i.ValorEmPerda));
            Assert.Equal(500m, visao.Sum(i => i.ValorEmExposicao));
            Assert.Equal(5, visao.Sum(i => i.Ocorrencias));
        }
    }

    [Fact]
    public void Ordena_pelo_maior_valor_em_perda_e_nomeia_a_loja()
    {
        var r = Cenario();

        Assert.Equal("L01", r.PorLoja[0].Rotulo);   // 140 de perda
        Assert.Equal(140m, r.PorLoja[0].ValorEmPerda);
        Assert.Equal("L02", r.PorLoja[1].Rotulo);   // 100 de perda
        Assert.Equal("2026-08", r.PorMes[0].Rotulo); // 40 + 70 + 30
        Assert.Equal(140m, r.PorMes[0].ValorEmPerda);
    }

    [Fact]
    public void Fornecedor_agrupa_por_cnpj_e_venda_vai_para_o_balde_proprio()
    {
        var r = Cenario();

        var a = r.PorFornecedor.Single(i => i.Rotulo == "Forn A");
        Assert.Equal(140m, a.ValorEmPerda);
        Assert.Equal("NotaSemLancamento", a.TipoDeMaiorValor);

        var b = r.PorFornecedor.Single(i => i.Rotulo == "Forn B");
        Assert.Equal(70m, b.ValorEmPerda);
        Assert.Equal(500m, b.ValorEmExposicao);

        var vendas = r.PorFornecedor.Single(i => i.Rotulo == RankingCalculo.SemFornecedor);
        Assert.Equal(30m, vendas.ValorEmPerda);
    }

    [Fact]
    public void Exposicao_nunca_entra_na_perda()
    {
        var ncm = Cenario().PorTipo.Single(i => i.Rotulo == "NcmDiferente");

        Assert.Equal(0m, ncm.ValorEmPerda);
        Assert.Equal(500m, ncm.ValorEmExposicao);
    }

    [Fact]
    public void Periodo_filtra_antes_de_somar()
    {
        var r = Cenario(inicio: "2026-08", fim: "2026-08");

        Assert.Equal(3, r.TotalOcorrencias);
        Assert.Equal(140m, r.TotalEmPerda);
        Assert.Equal(0m, r.TotalEmExposicao);
        Assert.Equal("2026-08", Assert.Single(r.PorMes).Rotulo);
    }

    [Fact]
    public void Sem_problemas_devolve_tudo_vazio()
    {
        var r = RankingCalculo.Calcular(Array.Empty<ProblemaRanking>(), Nomes);

        Assert.Equal(0, r.TotalOcorrencias);
        Assert.Empty(r.PorLoja);
        Assert.Empty(r.PorFornecedor);
    }
}