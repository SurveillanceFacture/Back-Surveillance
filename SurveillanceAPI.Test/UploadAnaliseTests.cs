using System.Text;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Core.Engine;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Impacto;
using SurveillanceAPI.Core.Regras;

namespace SurveillanceAPI.Test;

public class UploadAnaliseTests
{
    private static readonly string Chave = new('1', 44);
    private static readonly string OutraChave = new('2', 44);
    private const string EanArroz = "7899259880005";
    private const string EanDesconhecido = "7890000000000";

    private static readonly ProdutoCatalogo[] Catalogo =
    {
        new("P001", EanArroz, "10063021", "UN", "CX", 6m)
    };

    // ---------- helpers ----------

    private static AnalisadorDocumento Analisador() =>
       new(new ConciliacaoEngine(new IConciliacaoRegra[]
       {
          new QuantidadeRegra(),
          new ValorUnitarioRegra(),
          new NcmRegra(),
          new CfopRegra(),
          new UnidadeMedidaRegra()
       }, new CalculadoraImpactoService()));

    private static ItemNotaFiscalDto ItemNota(int n, string ean, string unidade, decimal qtd, decimal vu, decimal total) =>
        new() { NumeroItem = n, Ean = ean, Unidade = unidade, Quantidade = qtd, ValorUnitario = vu, ValorTotal = total, NCM = "10063021" };

    private static NotaFiscalDto Nota(bool naoAutorizada = false, params ItemNotaFiscalDto[] itens) =>
        new()
        {
            ChaveAcesso = Chave, NumeroNota = 50001, TipoOperacao = "ENTRADA", Itens = itens.ToList(),
            NaoAutorizada = naoAutorizada, StatusProtocolo = naoAutorizada ? "110" : "100"
        };

    private static ItemMovimentacaoErpDto ItemErp(string codigo, decimal qtd, decimal vu, decimal total, string ean = "") =>
        new() { CodigoProduto = codigo, Ean = ean, Quantidade = qtd, Unidade = "UN", ValorUnitario = vu, ValorTotal = total };

    private static MovimentacaoErpDto Erp(string chave, params ItemMovimentacaoErpDto[] itens) =>
        new()
        {
            Movimentacoes = new List<LancamentoMovimentacaoDto>
            {
                new() { IdLancamento = "L01-000001", Tipo = "SAIDA", Documento = new DocumentoMovimentacaoDto { Chave = chave }, Itens = itens.ToList() }
            }
        };

    private static AnaliseDocumento Compor(NotaFiscalDto nota, MovimentacaoErpDto erp) =>
        ComposicaoAnalise.Compor(nota, erp, Catalogo, Analisador());

    // ---------- nota sem lançamento / nota cancelada ----------

    [Fact]
    public void Nota_sem_lancamento_no_ERP_vira_divergencia_e_nao_excecao()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));

        var r = Compor(nota, Erp(OutraChave, ItemErp("P001", 12m, 20m, 240m)));

        var d = Assert.Single(r.Divergencias);
        Assert.Equal(TiposFato.NotaSemLancamento, d.Divergencia.TipoDivergencia);
        Assert.Equal("Alta", d.Divergencia.Gravidade);
        Assert.Equal(MotivosSemCorrecao.NotaSemLancamento, d.MotivoSemCorrecao);
        Assert.Empty(r.Planos);
    }

    [Fact]
    public void Nota_cancelada_ou_denegada_que_esta_lancada_no_ERP_e_divergencia_critica()
    {
        var nota = Nota(true, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));

        var r = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m)));

        var d = Assert.Single(r.Divergencias);
        Assert.Equal(TiposFato.NotaNaoAutorizadaLancada, d.Divergencia.TipoDivergencia);
        Assert.Equal("Critica", d.Divergencia.Gravidade);
    }

    [Fact]
    public void Nota_cancelada_sem_lancamento_no_ERP_esta_correta_e_nao_gera_divergencia()
    {
        var nota = Nota(true, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));

        var r = Compor(nota, Erp(OutraChave));

        Assert.Empty(r.Divergencias);
    }

    // ---------- comparação normal ----------

    [Fact]
    public void Compra_em_caixa_contra_ERP_em_unidade_conforme_nao_gera_divergencia()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));

        var r = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m)));

        Assert.Empty(r.Divergencias);
    }

    [Fact]
    public void Quantidade_diferente_no_ERP_continua_sendo_detectada_depois_de_normalizar()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));

        var r = Compor(nota, Erp(Chave, ItemErp("P001", 10m, 20m, 200m)));

        var d = Assert.Single(r.Divergencias);
        Assert.Equal("Quantidade", d.Divergencia.CampoComparado);
    }

    // ---------- o que o catálogo não deixa conferir ----------

    [Fact]
    public void EAN_fora_do_catalogo_substitui_o_item_nao_lancado_pela_causa_real()
    {
        var nota = Nota(false,
            ItemNota(1, EanArroz, "CX", 2m, 120m, 240m),
            ItemNota(2, EanDesconhecido, "CX", 1m, 60m, 60m));

        var r = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m)));

        var d = Assert.Single(r.Divergencias);
        Assert.Equal(TiposFato.ProdutoNaoCadastrado, d.Divergencia.TipoDivergencia);
        Assert.Equal(2, d.Divergencia.NumeroItem);
        Assert.Equal(MotivosSemCorrecao.CatalogoDesatualizado, d.MotivoSemCorrecao);
        Assert.DoesNotContain(r.Divergencias, x => x.Divergencia.TipoDivergencia == "ItemNaoLancadoNoErp");
    }

    [Fact]
    public void Unidade_sem_fator_troca_as_diferencas_falsas_de_quantidade_por_um_aviso()
    {
        // 2 KG na nota contra 12 UN no ERP: a diferença seria falsa, a unidade é que não converte.
        var nota = Nota(false, ItemNota(1, EanArroz, "KG", 2m, 10m, 20m));

        var r = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m)));

        var d = Assert.Single(r.Divergencias);
        Assert.Equal(TiposFato.UnidadeSemFator, d.Divergencia.TipoDivergencia);
        Assert.Equal("Media", d.Divergencia.Gravidade);
        Assert.Empty(r.Planos);
    }

    [Fact]
    public void Item_do_ERP_fora_do_catalogo_substitui_o_item_so_no_ERP_pela_causa_real()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));
        var erp = Erp(Chave, ItemErp("P001", 12m, 20m, 240m), ItemErp("P999", 3m, 5m, 15m));

        var r = Compor(nota, erp);

        var d = Assert.Single(r.Divergencias);
        Assert.Equal(TiposFato.ProdutoErpNaoCadastrado, d.Divergencia.TipoDivergencia);
        Assert.Equal("P999", d.Divergencia.CodigoProduto);
        Assert.DoesNotContain(r.Divergencias, x => x.Divergencia.TipoDivergencia == ConciliacaoEngine.TipoItemSomenteNoErp);
    }

    [Fact]
    public void Item_da_nota_sem_EAN_continua_como_item_nao_lancado_e_nao_vira_produto_nao_cadastrado()
    {
        var nota = Nota(false, ItemNota(1, "", "UN", 1m, 5m, 5m));

        var r = Compor(nota, Erp(Chave));

        Assert.Contains(r.Divergencias, x => x.Divergencia.TipoDivergencia == "ItemNaoLancadoNoErp");
        Assert.DoesNotContain(r.Divergencias, x => x.Divergencia.TipoDivergencia == TiposFato.ProdutoNaoCadastrado);
    }

    [Fact]
    public void Pendencia_do_ERP_so_e_coletada_para_os_lancamentos_da_chave_informada()
    {
        var erp = Erp(OutraChave, ItemErp("P999", 1m, 1m, 1m));
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 1m, 60m, 60m));

        Assert.Empty(NormalizadorErp.Normalizar(nota, erp, Catalogo, Chave).Pendencias);
        Assert.Empty(NormalizadorErp.Normalizar(nota, erp, Catalogo).Pendencias);
        Assert.Single(NormalizadorErp.Normalizar(nota, erp, Catalogo, OutraChave).Pendencias,
            p => p.Tipo == TiposPendencia.ProdutoErpNaoCadastrado && p.CodigoProduto == "P999");
    }

    // ---------- texto sem IA ----------

    [Fact]
    public async Task Texto_de_nota_sem_lancamento_nao_fala_em_item()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));
        var analise = Compor(nota, Erp(OutraChave));

        var r = await new TranscritorSomenteTemplate().TranscreverAsync(analise);

        var texto = Assert.Single(r.Itens);
        Assert.False(texto.PorIa);
        Assert.StartsWith("Nota fiscal: não tem nenhum lançamento no ERP.", texto.Texto);
        Assert.Contains("Sem correção automática", texto.Texto);
        Assert.DoesNotContain("Item", texto.Texto);
    }

    [Fact]
    public async Task Texto_de_produto_nao_cadastrado_cita_item_e_ean()
    {
        var nota = Nota(false,
            ItemNota(1, EanArroz, "CX", 2m, 120m, 240m),
            ItemNota(2, EanDesconhecido, "CX", 1m, 60m, 60m));
        var analise = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m)));

        var r = await new TranscritorSomenteTemplate().TranscreverAsync(analise);

        var texto = Assert.Single(r.Itens).Texto;
        Assert.StartsWith($"Item 2 (EAN {EanDesconhecido}): o EAN do item não consta no catálogo de produtos", texto);
        Assert.Contains("atualize o catálogo", texto);
    }

    [Fact]
    public async Task Texto_de_item_do_ERP_fora_do_catalogo_cita_o_codigo()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));
        var analise = Compor(nota, Erp(Chave, ItemErp("P001", 12m, 20m, 240m), ItemErp("P999", 3m, 5m, 15m)));

        var r = await new TranscritorSomenteTemplate().TranscreverAsync(analise);

        Assert.StartsWith("Item do ERP (código P999):", Assert.Single(r.Itens).Texto);
    }

    [Fact]
    public async Task Resumo_conta_as_divergencias_do_upload()
    {
        var nota = Nota(false, ItemNota(1, EanArroz, "CX", 2m, 120m, 240m));
        var analise = Compor(nota, Erp(OutraChave));

        var r = await new TranscritorSomenteTemplate().TranscreverAsync(analise);

        Assert.StartsWith("Foi encontrada 1 divergência", r.Resumo);
        Assert.False(r.ResumoPorIa);
    }

    // ---------- arquivo do ERP ----------

    private const string ErpJson = """
    {
      "loja": "L01",
      "competencia": "2026-07",
      "sistema": "ERP BomGestor v3.2",
      "gerado_em": "2026-07-28T23:59:00",
      "total_movimentacoes": 1,
      "movimentacoes": [
        {
          "id_lancamento": "L01-000004",
          "tipo": "SAIDA",
          "data_lancamento": "2026-07-01T08:38:55",
          "documento": { "chave": "35260797880932000108650010000010041860137972", "modelo": "65", "serie": 1, "numero": 1004, "data_emissao": "2026-07-01" },
          "parceiro_cnpj": null,
          "itens": [ { "codigo_produto": "P012", "quantidade": 2, "unidade": "UN", "valor_unitario": 5.49, "valor_total": 10.98 } ],
          "valor_total": 10.98
        }
      ]
    }
    """;

    private static byte[] Bytes(string json, bool bom = false) =>
        (bom ? Encoding.UTF8.GetPreamble() : Array.Empty<byte>())
        .Concat(Encoding.UTF8.GetBytes(json)).ToArray();

    [Fact]
    public void Arquivo_real_do_ERP_e_validado()
    {
        var lido = ErpService.LerEValidar(Bytes(ErpJson));

        Assert.Equal("L01", lido.Erp.Loja.Codigo);
        Assert.Equal("2026-07", lido.Erp.Competencia);
        Assert.Single(lido.Erp.Movimentacoes);
        Assert.Contains("\"id_lancamento\"", lido.Conteudo);   // guarda o texto original
    }

    [Fact]
    public void Arquivo_do_ERP_com_BOM_e_aceito_e_o_BOM_nao_vai_para_o_conteudo_guardado()
    {
        var lido = ErpService.LerEValidar(Bytes(ErpJson, bom: true));

        Assert.StartsWith("{", lido.Conteudo.TrimStart());
        Assert.DoesNotContain('\uFEFF', lido.Conteudo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("não é json")]
    [InlineData("[]")]
    public void Arquivo_do_ERP_invalido_ou_vazio_e_recusado(string conteudo)
    {
        Assert.Throws<DomainException>(() => ErpService.LerEValidar(Bytes(conteudo)));
    }

    [Theory]
    [InlineData("2026-07", "2026-13")]
    [InlineData("2026-07", "2026-7")]
    [InlineData("2026-07", "")]
    public void Competencia_fora_do_formato_AAAA_MM_e_recusada(string de, string para)
    {
        var json = ErpJson.Replace($"\"competencia\": \"{de}\"", $"\"competencia\": \"{para}\"");

        var ex = Assert.Throws<DomainException>(() => ErpService.LerEValidar(Bytes(json)));
        Assert.Contains("AAAA-MM", ex.Message);
    }

    [Fact]
    public void Arquivo_do_ERP_com_total_diferente_do_declarado_e_recusado_como_incompleto()
    {
        var json = ErpJson.Replace("\"total_movimentacoes\": 1", "\"total_movimentacoes\": 556");

        var ex = Assert.Throws<DomainException>(() => ErpService.LerEValidar(Bytes(json)));
        Assert.Contains("incompleto", ex.Message);
    }

    [Fact]
    public void Arquivo_do_ERP_sem_total_declarado_nao_e_recusado_por_isso()
    {
        var json = ErpJson.Replace("\"total_movimentacoes\": 1,", "");

        Assert.Single(ErpService.LerEValidar(Bytes(json)).Erp.Movimentacoes);
    }

    [Fact]
    public void Arquivo_do_ERP_sem_codigo_de_loja_e_recusado()
    {
        var json = ErpJson.Replace("\"loja\": \"L01\"", "\"loja\": \"\"");

        var ex = Assert.Throws<DomainException>(() => ErpService.LerEValidar(Bytes(json)));
        Assert.Contains("código da loja", ex.Message);
    }

    [Fact]
    public void Arquivo_do_ERP_sem_movimentacoes_e_recusado()
    {
        const string json = """{ "loja": "L01", "competencia": "2026-07", "movimentacoes": [] }""";

        var ex = Assert.Throws<DomainException>(() => ErpService.LerEValidar(Bytes(json)));
        Assert.Contains("nenhuma movimentação", ex.Message);
    }
}
