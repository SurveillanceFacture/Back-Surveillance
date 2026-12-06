using SurveillanceAPI.Applications.Resumo;
using SurveillanceAPI.Applications.Transcricao;
using Xunit;

namespace SurveillanceAPI.Test;

public class FatosResumoTests
{
    private static FatosResumo Fatos() => new(
        Periodo: "2026-07 a 2026-09",
        VendasXml: "R$ 1.000,00", VendasErp: "R$ 980,00", VendasDiferenca: "R$ 20,00", VendasSentido: "abaixo do XML",
        ComprasXml: "R$ 2.000,00", ComprasErp: "R$ 2.050,50", ComprasDiferenca: "R$ 50,50", ComprasSentido: "acima do XML",
        NotasSemLancamento: 18, ValorNotasSemLancamento: "R$ 3.100,00",
        LancamentosSemNota: 12, ValorLancamentosSemNota: "R$ 4.495,48",
        TotalOcorrencias: 107, TotalEmPerda: "R$ 16.734,92", TotalEmExposicao: "R$ 9.000,00",
        LojaMaiorPerda: "Loja 03", ValorLojaMaiorPerda: "R$ 7.000,00",
        FornecedorMaiorPerda: "Forn A", ValorFornecedorMaiorPerda: "R$ 5.000,00",
        MesMaiorPerda: "2026-08", ValorMesMaiorPerda: "R$ 6.000,00",
        EstoqueAte: "2026-09", ProdutosComDiferencaDeEstoque: 40, ValorDiferencaDeEstoque: "R$ 1.234,00");

    [Fact]
    public void Template_cita_os_totais_e_passa_no_proprio_validador()
    {
        var f = Fatos();
        var texto = f.Template();

        Assert.Contains("R$ 16.734,92", texto);
        Assert.Contains("107 ocorrências", texto);
        Assert.Contains("Loja 03", texto);
        Assert.True(ValidadorTranscricao.EhValida(texto, f.ValoresPermitidos(), 40, 2000));
    }

    [Fact]
    public void Texto_da_ia_com_numero_inventado_e_rejeitado()
    {
        var f = Fatos();

        Assert.True(ValidadorTranscricao.EhValida(
            "O ERP registra R$ 980,00 em vendas contra R$ 1.000,00 nos XMLs, e foram 107 ocorrências.",
            f.ValoresPermitidos(), 40, 900));

        Assert.False(ValidadorTranscricao.EhValida(
            "O ERP registra R$ 981,00 em vendas contra R$ 1.000,00 nos XMLs, e foram 107 ocorrências.",
            f.ValoresPermitidos(), 40, 900));
    }

    [Fact]
    public void Texto_da_ia_com_explicacao_ou_recomendacao_e_rejeitado()
    {
        var f = Fatos();

        Assert.False(ValidadorTranscricao.EhValida(
            "A perda de R$ 16.734,92 provavelmente vem de falhas de digitação no ERP da Loja 03.",
            f.ValoresPermitidos(), 40, 900));
    }
}