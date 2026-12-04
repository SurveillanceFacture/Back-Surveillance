using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Applications.Fechamento;


public sealed record NotaFechamento(
    string Chave, Guid LojaId, string Competencia, TipoNotaFiscal Tipo,
    int NumeroNota, DateTime DataEmissao, decimal Valor, int Copias, bool NaoAutorizada);

public sealed record LancamentoFechamento(
    string Id, string Chave, Guid LojaId, string Competencia, TipoNotaFiscal Tipo,
    DateTimeOffset DataLancamento, decimal Valor, string? ParceiroCnpj = null);



public sealed record LinhaFechamento(
    Guid? LojaId, string Loja, string Competencia, string Tipo,
    decimal XmlBruto, decimal Copias, decimal Canceladas, decimal NaoAutorizadas, decimal XmlLiquido,
    decimal SemLancamento, decimal LancadasEmOutroMes, decimal DiferencaDeValor, decimal ErpEsperado,
    decimal ErpBruto, decimal LancamentosDuplicados, decimal LancamentosSemNota,
    decimal CanceladasLancadas, decimal NaoAutorizadasLancadas, decimal ErpLiquido,
    decimal NaoExplicado);

public sealed record ItemSemNota(
    string IdLancamento, string Loja, string Competencia, string Tipo, string Chave,
    decimal Valor, DateTimeOffset DataLancamento, string? ParceiroCnpj = null);

public sealed record ItemSemLancamento(
    string Chave, string Loja, string Competencia, string Tipo, int NumeroNota,
    DateTime DataEmissao, decimal Valor);

public sealed record ItemEmOutroMes(
    string Chave, string Loja, string Tipo, int NumeroNota,
    string CompetenciaDaNota, string CompetenciaDoLancamento, decimal Valor);

public sealed record ResultadoFechamento(
    IReadOnlyList<LinhaFechamento> Linhas,
    IReadOnlyList<LinhaFechamento> TotaisPorTipo,
    IReadOnlyList<ItemSemNota> LancamentosSemNota,
    IReadOnlyList<ItemSemLancamento> NotasSemLancamento,
    IReadOnlyList<ItemEmOutroMes> LancadasEmOutroMes,
    decimal MaiorNaoExplicado);


public static class FechamentoCalculo
{
    private readonly record struct Chave(Guid LojaId, string Competencia, TipoNotaFiscal Tipo);

    private sealed class Celula
    {
        public decimal XmlBruto, Copias, Canceladas, NaoAutorizadas;
        public decimal SemLancamento, Entram, Saem, DiferencaValor;
        public decimal ErpBruto, Duplicados, SemNota, CanceladasLancadas, NaoAutorizadasLancadas;
    }

    public static ResultadoFechamento Calcular(
        IReadOnlyCollection<NotaFechamento> notas,
        IReadOnlyCollection<LancamentoFechamento> lancamentos,
        IReadOnlySet<string> chavesCanceladas,
        IReadOnlyDictionary<Guid, string> nomesLojas,
        string? inicio = null,
        string? fim = null)
    {
        string Nome(Guid id) => nomesLojas.TryGetValue(id, out var n) ? n : id.ToString();

        var porChave = new Dictionary<string, NotaFechamento>(StringComparer.Ordinal);
        foreach (var n in notas) porChave.TryAdd(n.Chave, n);

        var celulas = new Dictionary<Chave, Celula>();
        Celula Cel(Guid loja, string competencia, TipoNotaFiscal tipo)
        {
            var k = new Chave(loja, competencia, tipo);
            if (!celulas.TryGetValue(k, out var c)) celulas[k] = c = new Celula();
            return c;
        }

        // ---- lado do XML ----
        foreach (var n in porChave.Values)
        {
            var c = Cel(n.LojaId, n.Competencia, n.Tipo);
            var copias = Math.Max(1, n.Copias);
            c.XmlBruto += n.Valor * copias;
            c.Copias += n.Valor * (copias - 1);

            if (chavesCanceladas.Contains(n.Chave)) c.Canceladas += n.Valor;
            else if (n.NaoAutorizada) c.NaoAutorizadas += n.Valor;
        }

        // ---- lado do ERP ----
        var semNota = new List<ItemSemNota>();
        var emOutroMes = new List<ItemEmOutroMes>();
        var lancadas = new HashSet<string>(StringComparer.Ordinal);

        foreach (var l in lancamentos)
            Cel(l.LojaId, l.Competencia, l.Tipo).ErpBruto += l.Valor;

        foreach (var grupo in lancamentos.GroupBy(l => l.Chave, StringComparer.Ordinal))
        {
            var ordenados = grupo
                .OrderBy(l => l.DataLancamento)
                .ThenBy(l => l.Id, StringComparer.Ordinal)
                .ToList();

            var primeiro = ordenados[0];

            foreach (var extra in ordenados.Skip(1))
                Cel(extra.LojaId, extra.Competencia, extra.Tipo).Duplicados += extra.Valor;

            var c0 = Cel(primeiro.LojaId, primeiro.Competencia, primeiro.Tipo);

            if (!porChave.TryGetValue(grupo.Key, out var nota))
            {
                c0.SemNota += primeiro.Valor;
                semNota.Add(new ItemSemNota(
                    primeiro.Id, Nome(primeiro.LojaId), primeiro.Competencia, primeiro.Tipo.ToString(),
                    primeiro.Chave, Arredondar(primeiro.Valor), primeiro.DataLancamento, primeiro.ParceiroCnpj));
                continue;
            }

            lancadas.Add(grupo.Key);

            if (chavesCanceladas.Contains(nota.Chave)) { c0.CanceladasLancadas += primeiro.Valor; continue; }
            if (nota.NaoAutorizada) { c0.NaoAutorizadasLancadas += primeiro.Valor; continue; }

            c0.DiferencaValor += primeiro.Valor - nota.Valor;

            if (primeiro.LojaId != nota.LojaId || primeiro.Competencia != nota.Competencia || primeiro.Tipo != nota.Tipo)
            {
                c0.Entram += nota.Valor;
                Cel(nota.LojaId, nota.Competencia, nota.Tipo).Saem += nota.Valor;
                emOutroMes.Add(new ItemEmOutroMes(
                    nota.Chave, Nome(nota.LojaId), nota.Tipo.ToString(), nota.NumeroNota,
                    nota.Competencia, primeiro.Competencia, Arredondar(nota.Valor)));
            }
        }

        // ---- notas válidas que o ERP não tem ----
        var semLancamento = new List<ItemSemLancamento>();
        foreach (var n in porChave.Values)
        {
            if (lancadas.Contains(n.Chave) || chavesCanceladas.Contains(n.Chave) || n.NaoAutorizada) continue;

            Cel(n.LojaId, n.Competencia, n.Tipo).SemLancamento += n.Valor;
            semLancamento.Add(new ItemSemLancamento(
                n.Chave, Nome(n.LojaId), n.Competencia, n.Tipo.ToString(), n.NumeroNota,
                n.DataEmissao, Arredondar(n.Valor)));
        }

        // ---- linhas ----
        bool NoPeriodo(string competencia) =>
            (inicio is null || string.CompareOrdinal(competencia, inicio) >= 0)
            && (fim is null || string.CompareOrdinal(competencia, fim) <= 0);

        var linhas = celulas
            .Where(p => NoPeriodo(p.Key.Competencia))
            .OrderBy(p => Nome(p.Key.LojaId), StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Key.Competencia, StringComparer.Ordinal)
            .ThenBy(p => p.Key.Tipo)
            .Select(p => Linha(p.Key.LojaId, Nome(p.Key.LojaId), p.Key.Competencia, p.Key.Tipo.ToString(), p.Value))
            .ToList();

        var totais = linhas
            .GroupBy(l => l.Tipo)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => Somar(g.Key, g.ToList()))
            .ToList();

        return new ResultadoFechamento(
            linhas,
            totais,
            semNota.Where(i => NoPeriodo(i.Competencia)).OrderBy(i => i.DataLancamento).ToList(),
            semLancamento.Where(i => NoPeriodo(i.Competencia)).OrderBy(i => i.DataEmissao).ToList(),
            emOutroMes.Where(i => NoPeriodo(i.CompetenciaDaNota) || NoPeriodo(i.CompetenciaDoLancamento))
                .OrderBy(i => i.CompetenciaDaNota, StringComparer.Ordinal).ToList(),
            linhas.Count == 0 ? 0m : linhas.Max(l => Math.Abs(l.NaoExplicado)));
    }

    private static LinhaFechamento Linha(Guid loja, string nome, string competencia, string tipo, Celula c)
    {
        var xmlLiquido = c.XmlBruto - c.Copias - c.Canceladas - c.NaoAutorizadas;
        var emOutroMes = c.Entram - c.Saem;
        var esperado = xmlLiquido - c.SemLancamento + emOutroMes + c.DiferencaValor;
        var erpLiquido = c.ErpBruto - c.Duplicados - c.SemNota - c.CanceladasLancadas - c.NaoAutorizadasLancadas;

        return new LinhaFechamento(
            loja, nome, competencia, tipo,
            Arredondar(c.XmlBruto), Arredondar(c.Copias), Arredondar(c.Canceladas), Arredondar(c.NaoAutorizadas),
            Arredondar(xmlLiquido),
            Arredondar(c.SemLancamento), Arredondar(emOutroMes), Arredondar(c.DiferencaValor), Arredondar(esperado),
            Arredondar(c.ErpBruto), Arredondar(c.Duplicados), Arredondar(c.SemNota),
            Arredondar(c.CanceladasLancadas), Arredondar(c.NaoAutorizadasLancadas), Arredondar(erpLiquido),
            Arredondar(erpLiquido - esperado));
    }

    private static LinhaFechamento Somar(string tipo, IReadOnlyCollection<LinhaFechamento> l) => new(
        null, "Todas as lojas", "Período", tipo,
        l.Sum(x => x.XmlBruto), l.Sum(x => x.Copias), l.Sum(x => x.Canceladas), l.Sum(x => x.NaoAutorizadas),
        l.Sum(x => x.XmlLiquido),
        l.Sum(x => x.SemLancamento), l.Sum(x => x.LancadasEmOutroMes), l.Sum(x => x.DiferencaDeValor),
        l.Sum(x => x.ErpEsperado),
        l.Sum(x => x.ErpBruto), l.Sum(x => x.LancamentosDuplicados), l.Sum(x => x.LancamentosSemNota),
        l.Sum(x => x.CanceladasLancadas), l.Sum(x => x.NaoAutorizadasLancadas), l.Sum(x => x.ErpLiquido),
        l.Sum(x => x.NaoExplicado));

    private static decimal Arredondar(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}