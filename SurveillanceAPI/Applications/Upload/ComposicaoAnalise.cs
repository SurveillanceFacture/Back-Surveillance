using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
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
        // Na perspectiva da loja: modelo 55 é compra/ENTRADA; modelo 65 é venda/SAIDA.
        var tipoEsperado = nota.Modelo == 55 ? "ENTRADA" : "SAIDA";
        var tiposEncontrados = lancamentos.Select(m => (m.Tipo ?? string.Empty).Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal).ToList();
        if (lancamentos.Any(m => !string.Equals(m.Tipo, tipoEsperado, StringComparison.OrdinalIgnoreCase)))
            extras.Add(MovimentacaoIncompativel(nota, tipoEsperado, tiposEncontrados));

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

    // Transforma as pendências do normalizador em achados de cadastro (catálogo e unidade) e tira da análise
    // a quantidade e o valor unitário dos itens que não puderam ir para a unidade de estoque: comparar CX com UN
    // só produziria divergências falsas. O que o catálogo não explica continua sendo conferido normalmente.
    private static AnaliseDocumento Ajustar(
        AnaliseDocumento analise, IReadOnlyList<PendenciaNormalizacao> pendencias)
    {
        if (pendencias.Count == 0) return analise;

        var semConversao = pendencias
            .Where(p => p.Tipo is TiposPendencia.ProdutoNaoCadastrado or TiposPendencia.UnidadeSemFator)
            .Select(p => p.NumeroItem)
            .ToHashSet();

        var naoCadastradosNota = pendencias
            .Where(p => p.Tipo == TiposPendencia.ProdutoNaoCadastrado)
            .Select(p => p.NumeroItem)
            .ToHashSet();

        var naoCadastradosErp = pendencias
            .Where(p => p.Tipo == TiposPendencia.ProdutoErpNaoCadastrado && !string.IsNullOrWhiteSpace(p.CodigoProduto))
            .Select(p => p.CodigoProduto!.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var mantidas = analise.Divergencias
            .Where(a =>
            {
                var d = a.Divergencia;

                if (d.NumeroItem is { } n && semConversao.Contains(n)
                    && (d.CampoComparado is "Quantidade" or "ValorUnitario" or "Unidade" or "UnidadeMedida"))
                    return false;

                if (d.NumeroItem is { } itemNota && naoCadastradosNota.Contains(itemNota)
                    && d.TipoDivergencia is "ItemNaoLancadoNoErp" or "ItemAusenteNoErp")
                    return false;

                if (d.TipoDivergencia == Core.Engine.ConciliacaoEngine.TipoItemSomenteNoErp
                   && naoCadastradosErp.Count > 0
                   && (string.IsNullOrWhiteSpace(d.CodigoProduto)
                       || naoCadastradosErp.Contains(d.CodigoProduto.Trim())))
                    return false;

                return true;
            })
            .ToList();

        mantidas.AddRange(pendencias
            .Distinct()
            .Select(AchadoDePendencia)
            .OfType<DivergenciaAnalisada>());

        var planos = analise.Planos
            .Where(pl => mantidas.Any(a => a.Alteracao is not null && a.Alvo == pl.Alvo))
            .ToList();

        return new AnaliseDocumento(mantidas, planos);
    }

    private static DivergenciaAnalisada? AchadoDePendencia(PendenciaNormalizacao p)
{
    var ean = string.IsNullOrWhiteSpace(p.Ean) ? null : p.Ean;

    return p.Tipo switch
    {
        TiposPendencia.ProdutoNaoCadastrado => Nova(
            TiposFato.ProdutoNaoCadastrado, "Catalogo", nameof(GravidadeDivergencia.Media),
            p.NumeroItem, null, ean, null, null,
            $"O EAN do item {p.NumeroItem} não consta no catálogo de produtos.",
            "Cadastrar o produto no catálogo da loja e enviar a nota novamente.",
            MotivosSemCorrecao.CatalogoDesatualizado),

        TiposPendencia.UnidadeSemFator => Nova(
            TiposFato.UnidadeSemFator, "Unidade", nameof(GravidadeDivergencia.Media),
            p.NumeroItem, null, ean, p.Unidade, null,
            $"A unidade {p.Unidade} do item {p.NumeroItem} não tem fator de conversão no catálogo.",
            "Cadastrar o fator de conversão no catálogo e enviar a nota novamente.",
            MotivosSemCorrecao.UnidadeSemFator),

        TiposPendencia.ProdutoErpNaoCadastrado => Nova(
            TiposFato.ProdutoErpNaoCadastrado, "Catalogo", nameof(GravidadeDivergencia.Media),
            null, p.CodigoProduto, null, null, null,
            $"O código {p.CodigoProduto} do lançamento do ERP não consta no catálogo de produtos.",
            "Cadastrar o produto no catálogo da loja e enviar a nota novamente.",
            MotivosSemCorrecao.CatalogoDesatualizado),

        _ => null
    };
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

private static AnaliseDocumento Unica(DivergenciaAnalisada divergencia) =>
    new(new[] { divergencia }, Array.Empty<PlanoItem>());

private static DivergenciaAnalisada NotaSemLancamento(NotaFiscalDto nota) =>
    Nova(TiposFato.NotaSemLancamento, "Lancamento", nameof(GravidadeDivergencia.Alta),
        null, null, null, "Nota fiscal autorizada", "Lançamento ausente",
        $"A nota {nota.NumeroNota} não possui lançamento correspondente no ERP.",
        "Registrar a operação no ERP após conferência documental.", MotivosSemCorrecao.NotaSemLancamento);

private static DivergenciaAnalisada NotaNaoAutorizadaLancada(NotaFiscalDto nota) =>
    Nova(TiposFato.NotaNaoAutorizadaLancada, "Autorizacao", nameof(GravidadeDivergencia.Critica),
        null, null, null, nota.StatusProtocolo ?? "Não autorizada", "Lançamento encontrado",
        $"A nota {nota.NumeroNota} foi cancelada ou denegada, mas existe no ERP.",
        "Conferir e estornar o lançamento no ERP.", MotivosSemCorrecao.NotaNaoAutorizadaLancada);

private static DivergenciaAnalisada MovimentacaoIncompativel(
    NotaFiscalDto nota, string esperado, IReadOnlyCollection<string> encontrados) =>
    Nova(TiposFato.MovimentacaoIncompativel, "TipoMovimentacao", nameof(GravidadeDivergencia.Alta),
        null, null, null, esperado, string.Join(", ", encontrados),
        $"A nota {nota.NumeroNota} representa {esperado}, mas o ERP registrou: {string.Join(", ", encontrados)}.",
        "Conferir a natureza do lançamento no ERP e corrigir a direção da movimentação.",
        "A direção da movimentação do ERP não corresponde à operação fiscal")
        with { ImpactoFinanceiro = ImpactoDivergencia.Arredondar(nota.ValorTotal) };

private static DivergenciaAnalisada Nova(
    string tipo, string campo, string gravidade, int? numeroItem, string? codigoProduto,
    string? ean, string? valorXml, string? valorErp, string descricao, string acao, string? motivo) =>
    new(new DivergenciasDto
    {
        TipoDivergencia = tipo,
        CampoComparado = campo,
        Gravidade = gravidade,
        NumeroItem = numeroItem,
        CodigoProduto = codigoProduto,
        Ean = ean,
        ValorXML = valorXml,
        ValorERP = valorErp,
        Descricao = descricao,
        AcaoRecomendada = acao,
        DataDeteccao = DateTimeOffset.UtcNow
    }, null, null, motivo);

}
