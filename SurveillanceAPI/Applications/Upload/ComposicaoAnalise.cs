using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Services.Engine;

namespace SurveillanceAPI.Applications.Upload;

public static class ComposicaoAnalise
{
    public static AnaliseDocumento Compor(
    NotaFiscalDto nota,
    MovimentacaoErpDto erp,
    IReadOnlyCollection<ProdutoCatalogo> catalogo,
    AnalisadorDocumento analisador)
{
    var chave = ChaveDfe.Normalizar(nota.ChaveAcesso);

    // O primeiro lançamento (mais antigo) é o original; os demais da mesma chave são repetições.
    var lancamentos = erp.Movimentacoes
        .Where(m => ChaveDfe.Normalizar(m.Documento?.Chave) == chave)
        .OrderBy(m => m.DataLancamento)
        .ThenBy(m => m.IdLancamento, StringComparer.Ordinal)
        .ToList();

    var temLancamento = lancamentos.Count > 0;

    // Achados do documento inteiro, que valem mesmo quando o resto da análise é outra.
    var extras = new List<DivergenciaAnalisada>();
    if (nota.ChaveInvalida) extras.Add(ChaveInvalida(nota));

    AnaliseDocumento principal;

    if (nota.NaoAutorizada)
    {
        // Cancelada/denegada: não há o que comparar item a item. Lançada no ERP é problema; sem lançamento está certo.
        principal = temLancamento
            ? Unica(NotaNaoAutorizadaLancada(nota) with { ImpactoFinanceiro = ImpactoDivergencia.Arredondar(nota.ValorTotal) })
            : new AnaliseDocumento([], []);
    }
    else if (!temLancamento)
    {
        principal = Unica(NotaSemLancamento(nota) with { ImpactoFinanceiro = ImpactoDivergencia.Arredondar(nota.ValorTotal) });
    }
    else
    {
        var repetidos = lancamentos.Skip(1).ToList();
        if (repetidos.Count > 0) extras.Add(LancamentoDuplicado(nota, repetidos));

        var erpUnico = repetidos.Count == 0 ? erp : SemLancamentos(erp, repetidos);
        var normalizado = NormalizadorErp.Normalizar(nota, erpUnico, catalogo, chave);
        var analise = analisador.Analisar(normalizado.Nota, normalizado.Erp, ncmVemDoCadastro: true);

        analise = Ajustar(analise, normalizado.Pendencias);
        analise = UnidadesNaoConvertidas(analise, nota, RegistroFiscal.PorEan(catalogo));

        var conferido = normalizado.Erp.Movimentacoes
            .FirstOrDefault(m => ChaveDfe.Normalizar(m.Documento?.Chave) == chave);

        principal = ImpactoDivergencia.Preencher(analise, normalizado.Nota, conferido);
    }

    return extras.Count == 0
        ? principal
        : new AnaliseDocumento(principal.Divergencias.Concat(extras).ToList(), principal.Planos);
}

private static MovimentacaoErpDto SemLancamentos(
    MovimentacaoErpDto erp, IReadOnlyCollection<LancamentoMovimentacaoDto> remover) => new()
{
    Loja = erp.Loja,
    Competencia = erp.Competencia,
    Sistema = erp.Sistema,
    Gerado_em = erp.Gerado_em,
    TotalMovimentacoes = erp.TotalMovimentacoes,
    Movimentacoes = erp.Movimentacoes.Where(m => !remover.Any(r => ReferenceEquals(r, m))).ToList()
};

// Nota em unidade de compra (CX) lançada com a mesma quantidade em UN: o motor vê "30 x 5" e "13,005 x 78,03",
// duas divergências falsas. Elas viram uma só, com o impacto em unidades e em R$ no custo unitário.
private static AnaliseDocumento UnidadesNaoConvertidas(
    AnaliseDocumento analise, NotaFiscalDto nota, IReadOnlyDictionary<string, ProdutoCatalogo> porEan)
{
    var remover = new List<DivergenciaAnalisada>();
    var novas = new List<DivergenciaAnalisada>();

    foreach (var a in analise.Divergencias)
    {
        var d = a.Divergencia;
        if (d.CampoComparado != "Quantidade" || d.NumeroItem is not { } n) continue;

        var original = nota.Itens.FirstOrDefault(i => i.NumeroItem == n);
        if (original is null) continue;
        if (!porEan.TryGetValue((original.Ean ?? string.Empty).Trim(), out var produto)) continue;
        if (produto.Fator <= 1 || produto.UnidadeCompra.Length == 0) continue;

        var unidadeNota = (original.Unidade ?? string.Empty).Trim();
        if (!string.Equals(unidadeNota, produto.UnidadeCompra, StringComparison.OrdinalIgnoreCase)) continue;

        // O ERP lançou exatamente a quantidade em caixas, sem multiplicar pelo fator.
        if (ImpactoDivergencia.Ler(d.ValorERP) != original.Quantidade) continue;

        remover.Add(a);

        // O valor unitário só some se o ERP também usou o preço da caixa; outro valor é erro à parte.
        remover.AddRange(analise.Divergencias.Where(x =>
            x.Divergencia.NumeroItem == n
            && x.Divergencia.CampoComparado == "ValorUnitario"
            && ImpactoDivergencia.Ler(x.Divergencia.ValorERP) == original.ValorUnitario));

        var unidades = original.Quantidade * produto.Fator - original.Quantidade;
        var custoUnidade = original.ValorUnitario / produto.Fator;

        novas.Add(Nova(
                TiposFato.UnidadeNaoConvertida, "Unidade", nameof(GravidadeDivergencia.Alta),
                n, produto.Codigo, original.Ean,
                $"{original.Quantidade * produto.Fator} {produto.UnidadeEstoque}",
                $"{original.Quantidade} {produto.UnidadeEstoque}",
                $"O item {n} veio em {produto.UnidadeCompra} (fator {produto.Fator}) mas foi lançado como {original.Quantidade} unidade(s) de estoque.",
                "Ajustar a quantidade e o valor unitário do lançamento no ERP para a unidade de estoque.",
                MotivosSemCorrecao.UnidadeNaoConvertida)
            with
            {
                ImpactoUnidades = unidades,
                ImpactoFinanceiro = ImpactoDivergencia.Arredondar(unidades * custoUnidade)
            });
    }

    if (remover.Count == 0) return analise;

    var mantidas = analise.Divergencias.Where(a => !remover.Contains(a)).ToList();
    mantidas.AddRange(novas);

    var planos = analise.Planos
        .Where(pl => mantidas.Any(a => a.Alteracao is not null && a.Alvo == pl.Alvo))
        .ToList();

    return new AnaliseDocumento(mantidas, planos);
}

private static DivergenciaAnalisada ChaveInvalida(NotaFiscalDto nota) =>
    Nova(TiposFato.ChaveInvalida, "ChaveAcesso", nameof(GravidadeDivergencia.Critica),
            null, null, null, "Dígito verificador inválido", "Chave válida",
            $"A chave de acesso da nota {nota.NumeroNota} tem dígito verificador inválido.",
            "Verificar a autenticidade do documento na origem antes de aproveitar crédito.",
            MotivosSemCorrecao.ChaveInvalida)
        with { ImpactoFinanceiro = ImpactoDivergencia.Arredondar(nota.ValorTotal) };

private static DivergenciaAnalisada LancamentoDuplicado(
    NotaFiscalDto nota, IReadOnlyList<LancamentoMovimentacaoDto> repetidos)
{
    var itens = repetidos.SelectMany(l => l.Itens).Where(i => i is not null).ToList();

    return Nova(TiposFato.LancamentoDuplicado, "Lancamento", nameof(GravidadeDivergencia.Alta),
            null, null, null, "1 lançamento", $"{repetidos.Count + 1} lançamentos",
            $"A nota {nota.NumeroNota} foi lançada {repetidos.Count + 1} vezes no ERP.",
            "Estornar o lançamento repetido no ERP.",
            MotivosSemCorrecao.LancamentoDuplicado)
        with
        {
            ImpactoFinanceiro = ImpactoDivergencia.Arredondar(itens.Sum(i => i.ValorTotal)),
            ImpactoUnidades = itens.Sum(i => i.Quantidade)
        };
}
}
