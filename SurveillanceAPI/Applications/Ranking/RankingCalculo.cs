namespace SurveillanceAPI.Applications.Ranking;

public sealed record ProblemaRanking(
    string Tipo, Guid LojaId, string Competencia,
    string? FornecedorCnpj, string? FornecedorNome,
    decimal Valor, bool EhExposicao);



public sealed record ItemRanking(
    string Chave, string Rotulo, int Ocorrencias,
    decimal ValorEmPerda, decimal ValorEmExposicao, string TipoDeMaiorValor);

public sealed record ResultadoRanking(
    IReadOnlyList<ItemRanking> PorLoja,
    IReadOnlyList<ItemRanking> PorMes,
    IReadOnlyList<ItemRanking> PorFornecedor,
    IReadOnlyList<ItemRanking> PorTipo,
    int TotalOcorrencias,
    decimal TotalEmPerda,
    decimal TotalEmExposicao);

public static class RankingCalculo
{
    public const string SemFornecedor = "Vendas da própria loja (sem fornecedor)";

    public static ResultadoRanking Calcular(
        IReadOnlyCollection<ProblemaRanking> problemas,
        IReadOnlyDictionary<Guid, string> nomesLojas,
        string? inicio = null,
        string? fim = null)
    {
        var lista = problemas
            .Where(p => (inicio is null || string.CompareOrdinal(p.Competencia, inicio) >= 0)
                     && (fim is null || string.CompareOrdinal(p.Competencia, fim) <= 0))
            .ToList();

        string Loja(Guid id) => nomesLojas.TryGetValue(id, out var n) ? n : id.ToString();

        var porLoja = Agrupar(lista, p => p.LojaId.ToString(), p => Loja(p.LojaId));
        var porMes = Agrupar(lista, p => p.Competencia, p => p.Competencia);
        var porFornecedor = Agrupar(
            lista,
            p => string.IsNullOrEmpty(p.FornecedorCnpj) ? string.Empty : p.FornecedorCnpj,
            p => string.IsNullOrEmpty(p.FornecedorCnpj) ? SemFornecedor : (p.FornecedorNome ?? p.FornecedorCnpj));
        var porTipo = Agrupar(lista, p => p.Tipo, p => p.Tipo);

        return new ResultadoRanking(
            porLoja, porMes, porFornecedor, porTipo,
            lista.Count,
            Arredondar(lista.Where(p => !p.EhExposicao).Sum(p => p.Valor)),
            Arredondar(lista.Where(p => p.EhExposicao).Sum(p => p.Valor)));
    }

    private static List<ItemRanking> Agrupar(
        IReadOnlyCollection<ProblemaRanking> lista,
        Func<ProblemaRanking, string> chave,
        Func<ProblemaRanking, string> rotulo)
    {
        return lista
            .GroupBy(chave, StringComparer.Ordinal)
            .Select(g =>
            {
                var fonte = g.Any(p => !p.EhExposicao) ? g.Where(p => !p.EhExposicao) : g;

                var tipoMaisCaro = fonte
                    .GroupBy(p => p.Tipo)
                    .OrderByDescending(t => t.Sum(p => p.Valor))
                    .ThenBy(t => t.Key, StringComparer.Ordinal)
                    .First().Key;

                return new ItemRanking(
                    g.Key,
                    rotulo(g.First()),
                    g.Count(),
                    Arredondar(g.Where(p => !p.EhExposicao).Sum(p => p.Valor)),
                    Arredondar(g.Where(p => p.EhExposicao).Sum(p => p.Valor)),
                    tipoMaisCaro);
            })
            .OrderByDescending(i => i.ValorEmPerda)
            .ThenByDescending(i => i.Ocorrencias)
            .ThenBy(i => i.Rotulo, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static decimal Arredondar(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}