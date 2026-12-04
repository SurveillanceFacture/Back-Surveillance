using SurveillanceAPI.Applications.Estoque;
using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Applications.Ranking;
using SurveillanceAPI.Applications.Transcricao;

namespace SurveillanceAPI.Applications.Resumo;

// Os únicos dados que a IA enxerga. Tudo já calculado pelo motor e já formatado em pt-BR.
public sealed record FatosResumo(
    string Periodo,
    string VendasXml, string VendasErp, string VendasDiferenca, string VendasSentido,
    string ComprasXml, string ComprasErp, string ComprasDiferenca, string ComprasSentido,
    int NotasSemLancamento, string ValorNotasSemLancamento,
    int LancamentosSemNota, string ValorLancamentosSemNota,
    int TotalOcorrencias, string TotalEmPerda, string TotalEmExposicao,
    string LojaMaiorPerda, string ValorLojaMaiorPerda,
    string FornecedorMaiorPerda, string ValorFornecedorMaiorPerda,
    string MesMaiorPerda, string ValorMesMaiorPerda,
    string EstoqueAte, int ProdutosComDiferencaDeEstoque, string ValorDiferencaDeEstoque)
{
    // Tudo que pode aparecer como número (ou contém dígitos) no texto da IA.
    public IEnumerable<string?> ValoresPermitidos() =>
    [
        Periodo, VendasXml, VendasErp, VendasDiferenca, ComprasXml, ComprasErp, ComprasDiferenca,
        NotasSemLancamento.ToString(), ValorNotasSemLancamento,
        LancamentosSemNota.ToString(), ValorLancamentosSemNota,
        TotalOcorrencias.ToString(), TotalEmPerda, TotalEmExposicao,
        LojaMaiorPerda, ValorLojaMaiorPerda, FornecedorMaiorPerda, ValorFornecedorMaiorPerda,
        MesMaiorPerda, ValorMesMaiorPerda,
        EstoqueAte, ProdutosComDiferencaDeEstoque.ToString(), ValorDiferencaDeEstoque
    ];

    // Texto sem IA: determinístico, usado como fallback e como referência do que a IA pode dizer.
    public string Template()
    {
        var partes = new List<string>
        {
            $"{Periodo}: as vendas somam {VendasXml} pelos XMLs e {VendasErp} no ERP (ERP {VendasSentido} em {VendasDiferenca}); " +
            $"as compras somam {ComprasXml} pelos XMLs e {ComprasErp} no ERP (ERP {ComprasSentido} em {ComprasDiferenca}).",

            $"Foram encontradas {TotalOcorrencias} ocorrências, com {TotalEmPerda} em perda e {TotalEmExposicao} em exposição fiscal (NCM divergente). " +
            $"{NotasSemLancamento} notas não foram lançadas ({ValorNotasSemLancamento}) e {LancamentosSemNota} lançamentos não têm nota ({ValorLancamentosSemNota}).",

            $"A maior perda está na loja {LojaMaiorPerda} ({ValorLojaMaiorPerda}), no fornecedor {FornecedorMaiorPerda} ({ValorFornecedorMaiorPerda}) " +
            $"e no mês {MesMaiorPerda} ({ValorMesMaiorPerda}).",

            $"No estoque até {EstoqueAte}, {ProdutosComDiferencaDeEstoque} produtos têm diferença entre notas e ERP, somando {ValorDiferencaDeEstoque} em módulo."
        };

        return string.Join(" ", partes);
    }
}

public static class MontadorFatosResumo
{
    private const string Nenhum = "nenhum";

    public static FatosResumo Montar(
        string? inicio, string? fim,
        ResultadoFechamento fechamento, ResultadoEstoque estoque, ResultadoRanking ranking)
    {
        var venda = fechamento.TotaisPorTipo.FirstOrDefault(l => l.Tipo == "Venda");
        var compra = fechamento.TotaisPorTipo.FirstOrDefault(l => l.Tipo == "Compra");

        var topLoja = ranking.PorLoja.FirstOrDefault();
        var topForn = ranking.PorFornecedor.FirstOrDefault(i => i.ValorEmPerda > 0);
        var topMes = ranking.PorMes.FirstOrDefault();

        return new FatosResumo(
            Periodo: inicio is null && fim is null ? "Todo o período carregado" : $"{inicio ?? "início"} a {fim ?? "fim"}",
            VendasXml: Moeda(venda?.XmlLiquido), VendasErp: Moeda(venda?.ErpLiquido),
            VendasDiferenca: Moeda(Modulo(venda)), VendasSentido: Sentido(venda),
            ComprasXml: Moeda(compra?.XmlLiquido), ComprasErp: Moeda(compra?.ErpLiquido),
            ComprasDiferenca: Moeda(Modulo(compra)), ComprasSentido: Sentido(compra),
            NotasSemLancamento: fechamento.NotasSemLancamento.Count,
            ValorNotasSemLancamento: Moeda(fechamento.NotasSemLancamento.Sum(n => n.Valor)),
            LancamentosSemNota: fechamento.LancamentosSemNota.Count,
            ValorLancamentosSemNota: Moeda(fechamento.LancamentosSemNota.Sum(n => n.Valor)),
            TotalOcorrencias: ranking.TotalOcorrencias,
            TotalEmPerda: Moeda(ranking.TotalEmPerda),
            TotalEmExposicao: Moeda(ranking.TotalEmExposicao),
            LojaMaiorPerda: topLoja?.Rotulo ?? Nenhum, ValorLojaMaiorPerda: Moeda(topLoja?.ValorEmPerda),
            FornecedorMaiorPerda: topForn?.Rotulo ?? Nenhum, ValorFornecedorMaiorPerda: Moeda(topForn?.ValorEmPerda),
            MesMaiorPerda: topMes?.Rotulo ?? Nenhum, ValorMesMaiorPerda: Moeda(topMes?.ValorEmPerda),
            EstoqueAte: estoque.Ate,
            ProdutosComDiferencaDeEstoque: estoque.PorLoja.Sum(l => l.ComDiferenca),
            ValorDiferencaDeEstoque: Moeda(estoque.PorLoja.Sum(l => l.ValorEmModulo)));
    }

    private static decimal Modulo(LinhaFechamento? l) => l is null ? 0m : Math.Abs(l.ErpLiquido - l.XmlLiquido);

    private static string Sentido(LinhaFechamento? l) =>
        l is null || l.ErpLiquido == l.XmlLiquido ? "igual ao XML"
        : l.ErpLiquido > l.XmlLiquido ? "acima do XML" : "abaixo do XML";

    private static string Moeda(decimal? v) =>
        "R$ " + (v ?? 0m).ToString(FormatoPtBr.Moeda, FormatoPtBr.Info);
}