using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Applications.Estoque;

// ---------- entrada ----------

public sealed record ProdutoEstoque(string Descricao, decimal CustoReferencia);

public sealed record SaldoInicialEstoque(Guid LojaId, string Produto, decimal Quantidade);

// QuantidadeEstoque = quantidade já em UN (null quando a unidade não pôde ser convertida).
// EmEmbalagem = a nota veio em caixa e foi convertida; QuantidadeNominal = o número que está escrito na nota.
public sealed record ItemNotaEstoque(
    string Produto, decimal? QuantidadeEstoque, decimal QuantidadeNominal, bool EmEmbalagem);

public sealed record NotaEstoque(
    string Chave, Guid LojaId, string Competencia, TipoNotaFiscal Tipo, bool NaoAutorizada,
    IReadOnlyList<ItemNotaEstoque> Itens);

public sealed record ItemLancamentoEstoque(string Produto, decimal Quantidade);

public sealed record LancamentoEstoque(
    string Id, string Chave, Guid LojaId, string Competencia, TipoNotaFiscal Tipo,
    DateTimeOffset DataLancamento, IReadOnlyList<ItemLancamentoEstoque> Itens);

// ---------- saída ----------

public static class CausaEstoque
{
    public const string LancamentoDuplicado = "LancamentoDuplicado";
    public const string LancamentoSemNota = "LancamentoSemNota";
    public const string NotaInvalidaLancada = "NotaInvalidaLancada";
    public const string NotaSemLancamento = "NotaSemLancamento";
    public const string UnidadeNaoConvertida = "UnidadeNaoConvertida";
    public const string QuantidadeDiferente = "QuantidadeDiferente";
}

// Unidades com sinal: efeito dessa causa em (estoque do ERP − estoque pelas notas).
public sealed record CausaDaDiferenca(string Causa, decimal Unidades, decimal Valor);

public sealed record LinhaEstoque(
    Guid LojaId, string Loja, string Produto, string Descricao,
    decimal Inicial,
    decimal EntradasNotas, decimal SaidasNotas, decimal FinalPelasNotas,
    decimal EntradasErp, decimal SaidasErp, decimal FinalNoErp,
    decimal Diferenca, decimal ValorDiferenca,
    IReadOnlyList<CausaDaDiferenca> Causas,
    decimal NaoExplicado,
    bool NegativoPelasNotas, bool NegativoNoErp);

public sealed record ResumoCausaEstoque(string Causa, int Ocorrencias, decimal UnidadesLiquidas, decimal ValorEmModulo);

public sealed record ResumoLojaEstoque(
    Guid LojaId, string Loja, int Produtos, int ComDiferenca, decimal ValorEmModulo,
    int NegativosNoErp, int NegativosPelasNotas);

public sealed record ResultadoEstoque(
    string Ate,
    IReadOnlyList<LinhaEstoque> Linhas,
    IReadOnlyList<ResumoLojaEstoque> PorLoja,
    IReadOnlyList<ResumoCausaEstoque> PorCausa,
    int ItensSemProduto,
    int ItensSemConversaoDeUnidade,
    decimal MaiorNaoExplicado);

// Estoque de cada produto no fim do período, de dois jeitos:
//   pelas notas: inicial + compras válidas − vendas válidas (em UN)
//   no ERP:      inicial + entradas lançadas − saídas lançadas
// A diferença é explicada por causa, na mesma lógica do fechamento. Valores a custo de referência.
public static class EstoqueCalculo
{
    private sealed class Acumulado
    {
        public decimal Inicial, EntradasNotas, SaidasNotas, EntradasErp, SaidasErp;
        public readonly Dictionary<string, decimal> Causas = new(StringComparer.Ordinal);

        public void Causa(string causa, decimal unidades)
        {
            if (unidades == 0) return;
            Causas[causa] = Causas.GetValueOrDefault(causa) + unidades;
        }
    }

    private static decimal Sinal(TipoNotaFiscal tipo) => tipo == TipoNotaFiscal.Compra ? 1m : -1m;

    public static ResultadoEstoque Calcular(
        string ate,
        IReadOnlyCollection<SaldoInicialEstoque> saldosIniciais,
        IReadOnlyCollection<NotaEstoque> notas,
        IReadOnlyCollection<LancamentoEstoque> lancamentos,
        IReadOnlySet<string> chavesCanceladas,
        IReadOnlyDictionary<(Guid LojaId, string Produto), ProdutoEstoque> produtos,
        IReadOnlyDictionary<Guid, string> nomesLojas)
    {
        string Nome(Guid id) => nomesLojas.TryGetValue(id, out var n) ? n : id.ToString();

        var contas = new Dictionary<(Guid, string), Acumulado>();
        Acumulado Conta(Guid loja, string produto)
        {
            if (!contas.TryGetValue((loja, produto), out var c)) contas[(loja, produto)] = c = new Acumulado();
            return c;
        }

        bool NoPeriodo(string competencia) => string.CompareOrdinal(competencia, ate) <= 0;

        var semProduto = 0;
        var semConversao = 0;

        foreach (var s in saldosIniciais) Conta(s.LojaId, s.Produto).Inicial += s.Quantidade;

        var notasPorChave = new Dictionary<string, NotaEstoque>(StringComparer.Ordinal);
        foreach (var n in notas) notasPorChave.TryAdd(n.Chave, n);

        bool Valida(NotaEstoque n) => !n.NaoAutorizada && !chavesCanceladas.Contains(n.Chave);

        // ---- estoque pelas notas ----
        foreach (var n in notasPorChave.Values.Where(n => NoPeriodo(n.Competencia) && Valida(n)))
        {
            foreach (var i in n.Itens)
            {
                if (string.IsNullOrWhiteSpace(i.Produto)) { semProduto++; continue; }
                if (i.QuantidadeEstoque is null) { semConversao++; continue; }

                var c = Conta(n.LojaId, i.Produto);
                if (n.Tipo == TipoNotaFiscal.Compra) c.EntradasNotas += i.QuantidadeEstoque.Value;
                else c.SaidasNotas += i.QuantidadeEstoque.Value;
            }
        }

        // ---- estoque no ERP ----
        var doPeriodo = lancamentos.Where(l => NoPeriodo(l.Competencia)).ToList();

        foreach (var l in doPeriodo)
        foreach (var i in l.Itens)
        {
            if (string.IsNullOrWhiteSpace(i.Produto)) continue;

            var c = Conta(l.LojaId, i.Produto);
            if (l.Tipo == TipoNotaFiscal.Compra) c.EntradasErp += i.Quantidade;
            else c.SaidasErp += i.Quantidade;
        }

        // ---- por que as duas contas diferem ----
        var lancadas = new HashSet<string>(StringComparer.Ordinal);

        foreach (var grupo in doPeriodo.GroupBy(l => l.Chave, StringComparer.Ordinal))
        {
            var ordenados = grupo
                .OrderBy(l => l.DataLancamento)
                .ThenBy(l => l.Id, StringComparer.Ordinal)
                .ToList();

            var primeiro = ordenados[0];

            foreach (var extra in ordenados.Skip(1))
            foreach (var i in extra.Itens.Where(i => !string.IsNullOrWhiteSpace(i.Produto)))
                Conta(extra.LojaId, i.Produto).Causa(CausaEstoque.LancamentoDuplicado, Sinal(extra.Tipo) * i.Quantidade);

            if (!notasPorChave.TryGetValue(grupo.Key, out var nota))
            {
                foreach (var i in primeiro.Itens.Where(i => !string.IsNullOrWhiteSpace(i.Produto)))
                    Conta(primeiro.LojaId, i.Produto).Causa(CausaEstoque.LancamentoSemNota, Sinal(primeiro.Tipo) * i.Quantidade);
                continue;
            }

            lancadas.Add(grupo.Key);

            if (!Valida(nota))
            {
                foreach (var i in primeiro.Itens.Where(i => !string.IsNullOrWhiteSpace(i.Produto)))
                    Conta(primeiro.LojaId, i.Produto).Causa(CausaEstoque.NotaInvalidaLancada, Sinal(primeiro.Tipo) * i.Quantidade);
                continue;
            }

            var noErp = primeiro.Itens
                .Where(i => !string.IsNullOrWhiteSpace(i.Produto))
                .GroupBy(i => i.Produto, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantidade), StringComparer.Ordinal);

            var naNota = nota.Itens
                .Where(i => !string.IsNullOrWhiteSpace(i.Produto))
                .GroupBy(i => i.Produto, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            foreach (var produto in noErp.Keys.Union(naNota.Keys, StringComparer.Ordinal))
            {
                var eq = noErp.GetValueOrDefault(produto);
                var itensNota = naNota.GetValueOrDefault(produto) ?? new List<ItemNotaEstoque>();

                // Item que não pôde ser convertido já foi contado à parte; não inventa causa para ele.
                if (itensNota.Any(i => i.QuantidadeEstoque is null)) continue;

                var fq = itensNota.Sum(i => i.QuantidadeEstoque!.Value);
                var nominal = itensNota.Sum(i => i.QuantidadeNominal);
                var efeito = (eq - fq) * Sinal(nota.Tipo);
                if (efeito == 0) continue;

                var causa = itensNota.Any(i => i.EmEmbalagem) && eq == nominal
                    ? CausaEstoque.UnidadeNaoConvertida
                    : CausaEstoque.QuantidadeDiferente;

                Conta(primeiro.LojaId, produto).Causa(causa, efeito);
            }
        }

        foreach (var n in notasPorChave.Values.Where(n => NoPeriodo(n.Competencia) && Valida(n) && !lancadas.Contains(n.Chave)))
        foreach (var i in n.Itens.Where(i => !string.IsNullOrWhiteSpace(i.Produto) && i.QuantidadeEstoque is not null))
            Conta(n.LojaId, i.Produto).Causa(CausaEstoque.NotaSemLancamento, -Sinal(n.Tipo) * i.QuantidadeEstoque!.Value);

        // ---- linhas ----
        var linhas = new List<LinhaEstoque>(contas.Count);

        foreach (var ((loja, produto), c) in contas)
        {
            var info = produtos.TryGetValue((loja, produto), out var p) ? p : new ProdutoEstoque(string.Empty, 0m);

            var finalNotas = c.Inicial + c.EntradasNotas - c.SaidasNotas;
            var finalErp = c.Inicial + c.EntradasErp - c.SaidasErp;
            var diferenca = finalErp - finalNotas;

            var causas = c.Causas
                .Where(k => k.Value != 0)
                .OrderBy(k => k.Key, StringComparer.Ordinal)
                .Select(k => new CausaDaDiferenca(k.Key, Qtd(k.Value), Reais(k.Value * info.CustoReferencia)))
                .ToList();

            linhas.Add(new LinhaEstoque(
                loja, Nome(loja), produto, info.Descricao,
                Qtd(c.Inicial), Qtd(c.EntradasNotas), Qtd(c.SaidasNotas), Qtd(finalNotas),
                Qtd(c.EntradasErp), Qtd(c.SaidasErp), Qtd(finalErp),
                Qtd(diferenca), Reais(diferenca * info.CustoReferencia),
                causas,
                Qtd(diferenca - c.Causas.Values.Sum()),
                finalNotas < 0, finalErp < 0));
        }

        linhas = linhas
            .OrderByDescending(l => Math.Abs(l.ValorDiferenca))
            .ThenBy(l => l.Loja, StringComparer.OrdinalIgnoreCase)
            .ThenBy(l => l.Produto, StringComparer.Ordinal)
            .ToList();

        var porLoja = linhas
            .GroupBy(l => (l.LojaId, l.Loja))
            .OrderBy(g => g.Key.Loja, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ResumoLojaEstoque(
                g.Key.LojaId, g.Key.Loja, g.Count(),
                g.Count(l => l.Diferenca != 0),
                Reais(g.Sum(l => Math.Abs(l.ValorDiferenca))),
                g.Count(l => l.NegativoNoErp), g.Count(l => l.NegativoPelasNotas)))
            .ToList();

        var porCausa = linhas
            .SelectMany(l => l.Causas)
            .GroupBy(c => c.Causa)
            .OrderByDescending(g => g.Sum(c => Math.Abs(c.Valor)))
            .Select(g => new ResumoCausaEstoque(
                g.Key, g.Count(), Qtd(g.Sum(c => c.Unidades)), Reais(g.Sum(c => Math.Abs(c.Valor)))))
            .ToList();

        return new ResultadoEstoque(
            ate, linhas, porLoja, porCausa, semProduto, semConversao,
            linhas.Count == 0 ? 0m : linhas.Max(l => Math.Abs(l.NaoExplicado)));
    }

    private static decimal Qtd(decimal v) => Math.Round(v, 4, MidpointRounding.AwayFromZero);
    private static decimal Reais(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}