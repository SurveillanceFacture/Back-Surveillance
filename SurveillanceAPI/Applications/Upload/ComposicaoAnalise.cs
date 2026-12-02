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
        var temLancamento = erp.Movimentacoes.Any(m => ChaveDfe.Normalizar(m.Documento?.Chave) == chave);

        if (nota.NaoAutorizada)
            return temLancamento
                ? Unica(NotaNaoAutorizadaLancada(nota))
                : new AnaliseDocumento([], []);

        if (!temLancamento)
            return Unica(NotaSemLancamento(nota));

        var normalizado = NormalizadorErp.Normalizar(nota, erp, catalogo, chave);
        var analise = analisador.Analisar(normalizado.Nota, normalizado.Erp, ncmVemDoCadastro: true);

        return Ajustar(analise, normalizado.Pendencias);
    }

    private static AnaliseDocumento Ajustar(AnaliseDocumento analise, IReadOnlyList<PendenciaNormalizacao> pendencias)
    {
        if (pendencias.Count == 0) return analise;

        var mantidas = analise.Divergencias.ToList();
        var novas = new List<DivergenciaAnalisada>();

        foreach (var p in pendencias)
        {
            switch (p.Tipo)
            {
                case TiposPendencia.ProdutoNaoCadastrado when p.Ean.Length > 0:
                    mantidas.RemoveAll(a => a.Divergencia.NumeroItem == p.NumeroItem);
                    novas.Add(ProdutoNaoCadastrado(p));
                    break;

                case TiposPendencia.UnidadeSemFator:
                    mantidas.RemoveAll(a => a.Divergencia.NumeroItem == p.NumeroItem);
                    novas.Add(UnidadeSemFator(p));
                    break;

                case TiposPendencia.ProdutoErpNaoCadastrado:
                    if (novas.Any(n => n.Divergencia.TipoDivergencia == TiposFato.ProdutoErpNaoCadastrado
                                       && n.Divergencia.CodigoProduto == p.CodigoProduto))
                        break;

                    mantidas.RemoveAll(a =>
                        a.Divergencia.TipoDivergencia == ConciliacaoEngine.TipoItemSomenteNoErp
                        && a.Divergencia.CodigoProduto == p.CodigoProduto
                        && string.IsNullOrWhiteSpace(a.Divergencia.Ean));
                    novas.Add(ProdutoErpNaoCadastrado(p));
                    break;
            }
        }

        mantidas.AddRange(novas);

        var planos = analise.Planos
            .Where(pl => mantidas.Any(a => a.Alteracao is not null && a.Alvo == pl.Alvo))
            .ToList();

        return new AnaliseDocumento(mantidas, planos);
    }

    private static AnaliseDocumento Unica(DivergenciaAnalisada d) => new([d], []);

    private static DivergenciaAnalisada NotaSemLancamento(NotaFiscalDto nota) =>
        Nova(TiposFato.NotaSemLancamento, "Lancamento", nameof(GravidadeDivergencia.Alta),
            null, null, null, "Nota emitida", "Sem lançamento",
            $"A nota {nota.NumeroNota} não tem nenhum lançamento no ERP.",
            "Lançar a nota no ERP ou confirmar por que não foi lançada.",
            MotivosSemCorrecao.NotaSemLancamento);

    private static DivergenciaAnalisada NotaNaoAutorizadaLancada(NotaFiscalDto nota) =>
        Nova(TiposFato.NotaNaoAutorizadaLancada, "Autorizacao", nameof(GravidadeDivergencia.Critica),
            null, null, null, $"Protocolo {nota.StatusProtocolo}", "Lançada",
            $"A nota {nota.NumeroNota} foi cancelada ou denegada, mas está lançada no ERP.",
            "Conferir e estornar o lançamento no ERP.",
            MotivosSemCorrecao.NotaNaoAutorizadaLancada);

    private static DivergenciaAnalisada ProdutoNaoCadastrado(PendenciaNormalizacao p) =>
        Nova(TiposFato.ProdutoNaoCadastrado, "Catalogo", nameof(GravidadeDivergencia.Alta),
            p.NumeroItem, null, p.Ean, "Consta na nota", "Fora do catálogo",
            $"O EAN {p.Ean} (item {p.NumeroItem}) não consta no catálogo de produtos.",
            "Atualizar o catálogo e enviar a nota novamente.",
            MotivosSemCorrecao.CatalogoDesatualizado);

    private static DivergenciaAnalisada UnidadeSemFator(PendenciaNormalizacao p) =>
        Nova(TiposFato.UnidadeSemFator, "Unidade", nameof(GravidadeDivergencia.Media),
            p.NumeroItem, null, p.Ean, p.Unidade, "Sem fator no catálogo",
            $"A unidade '{p.Unidade}' do item {p.NumeroItem} não tem fator de conversão no catálogo.",
            "Cadastrar o fator no catálogo e enviar a nota novamente.",
            MotivosSemCorrecao.UnidadeSemFator);

    private static DivergenciaAnalisada ProdutoErpNaoCadastrado(PendenciaNormalizacao p) =>
        Nova(TiposFato.ProdutoErpNaoCadastrado, "Catalogo", nameof(GravidadeDivergencia.Alta),
            null, p.CodigoProduto, null, "Não consta na nota", "Fora do catálogo",
            $"O produto de código {p.CodigoProduto} foi lançado no ERP, mas não consta no catálogo.",
            "Atualizar o catálogo e enviar a nota novamente.",
            MotivosSemCorrecao.CatalogoDesatualizado);

    private static DivergenciaAnalisada Nova(
        string tipo, string campo, string gravidade, int? numeroItem, string? codigoProduto, string? ean,
        string valorXml, string valorErp, string descricao, string acao, string motivoSemCorrecao) =>
        new(new DivergenciasDto
            {
                NumeroItem = numeroItem,
                CodigoProduto = codigoProduto,
                Ean = ean,
                TipoDivergencia = tipo,
                CampoComparado = campo,
                ValorXML = valorXml,
                ValorERP = valorErp,
                Gravidade = gravidade,
                Descricao = descricao,
                AcaoRecomendada = acao
            },
            Alvo: null, Alteracao: null, MotivoSemCorrecao: motivoSemCorrecao);
}
