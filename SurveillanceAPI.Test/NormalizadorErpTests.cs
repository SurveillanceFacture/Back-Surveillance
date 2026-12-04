using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Core.Engine;
using SurveillanceAPI.Core.Regras;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Impacto;
using System.Text.Json;

namespace SurveillanceAPI.Test;

public class NormalizadorErpTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly string Chave = new('1', 44);

    // Trechos copiados do formato real do ERP (l01_2026-07.json e produtos.json).
    private const string ErpRealJson = """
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
          "documento": {
            "chave": "35260797880932000108650010000010041860137972",
            "modelo": "65",
            "serie": 1,
            "numero": 1004,
            "data_emissao": "2026-07-01"
          },
          "parceiro_cnpj": null,
          "itens": [
            { "codigo_produto": "P012", "quantidade": 2, "unidade": "UN", "valor_unitario": 5.49, "valor_total": 10.98 }
          ],
          "valor_total": 10.98
        }
      ]
    }
    """;

    private const string CatalogoRealJson = """
    [
      {
        "codigo": "P001",
        "ean": "7899259880005",
        "descricao": "Arroz Tipo 1 Grão Nobre 5kg",
        "ncm": "10063021",
        "unidade_estoque": "UN",
        "embalagem_compra": { "unidade": "CX", "fator": 6 },
        "preco_venda": 27.9,
        "custo_referencia": 19.8,
        "categoria": "mercearia"
      }
    ]
    """;

    private static ProdutoCatalogo Prod(string codigo, string ean, string ncm = "10063021",
        string estoque = "UN", string compra = "CX", decimal fator = 6m) =>
        new(codigo, ean, ncm, estoque, compra, fator);

    private static NotaFiscalDto Nota(params ItemNotaFiscalDto[] itens) =>
        new() { ChaveAcesso = Chave, Itens = itens.ToList() };

    private static ItemNotaFiscalDto ItemXml(string ean, string unidade, decimal qtd, decimal vu, decimal total, int n = 1) =>
        new() { NumeroItem = n, Ean = ean, Unidade = unidade, Quantidade = qtd, ValorUnitario = vu, ValorTotal = total, NCM = "10063021" };

    private static MovimentacaoErpDto Erp(params ItemMovimentacaoErpDto[] itens) =>
        new()
        {
            Movimentacoes = new List<LancamentoMovimentacaoDto>
            {
                new() { IdLancamento = "L1", Documento = new DocumentoMovimentacaoDto { Chave = Chave }, Itens = itens.ToList() }
            }
        };

    // ---------- formato real do ERP ----------

    [Fact]
    public void Json_real_do_ERP_e_lido_com_loja_em_texto_competencia_mes_e_modelo_em_texto()
    {
        var erp = JsonSerializer.Deserialize<MovimentacaoErpDto>(ErpRealJson, Web)!;

        Assert.Equal("L01", erp.Loja.Codigo);
        Assert.Equal("2026-07", erp.Competencia);
        var doc = erp.Movimentacoes.Single().Documento;
        Assert.Equal(65, doc.Modelo);
        Assert.Equal(new DateOnly(2026, 7, 1), doc.DataEmissao);
        Assert.Equal("P012", erp.Movimentacoes.Single().Itens.Single().CodigoProduto);
    }

    [Fact]
    public void Loja_no_formato_antigo_de_objeto_continua_sendo_aceita()
    {
        const string json = """{ "loja": { "codigo": "L01", "cnpj": "12.345.678/0001-90" }, "movimentacoes": [] }""";

        var erp = JsonSerializer.Deserialize<MovimentacaoErpDto>(json, Web)!;

        Assert.Equal("L01", erp.Loja.Codigo);
        Assert.Equal("12.345.678/0001-90", erp.Loja.Cnpj);
    }

    [Fact]
    public void Catalogo_real_e_lido_com_ean_minusculo_e_embalagem_com_unidade()
    {
        var produtos = JsonSerializer.Deserialize<List<ProdutoErpDto>>(CatalogoRealJson, Web)!;

        var p = ProdutoCatalogo.De(produtos.Single());
        Assert.Equal("P001", p.Codigo);
        Assert.Equal("7899259880005", p.Ean);
        Assert.Equal("UN", p.UnidadeEstoque);
        Assert.Equal("CX", p.UnidadeCompra);
        Assert.Equal(6m, p.Fator);
    }

    // ---------- enriquecimento do ERP ----------

    [Fact]
    public void Item_do_ERP_recebe_ean_e_ncm_do_catalogo_pelo_codigo_do_produto()
    {
        var erp = Erp(new ItemMovimentacaoErpDto { CodigoProduto = "P001", Quantidade = 12m, Unidade = "UN" });

        var r = NormalizadorErp.Normalizar(Nota(), erp, new[] { Prod("P001", "7899259880005") });

        var item = r.Erp.Movimentacoes.Single().Itens.Single();
        Assert.Equal("7899259880005", item.Ean);
        Assert.Equal("10063021", item.NCM);
        Assert.Equal(12m, item.Quantidade);
    }

    [Fact]
    public void Ean_que_o_proprio_item_do_ERP_traz_tem_prioridade_sobre_o_catalogo()
    {
        var erp = Erp(new ItemMovimentacaoErpDto { CodigoProduto = "P001", Ean = "1111111111116", NCM = "99999999" });

        var r = NormalizadorErp.Normalizar(Nota(), erp, new[] { Prod("P001", "7899259880005") });

        var item = r.Erp.Movimentacoes.Single().Itens.Single();
        Assert.Equal("1111111111116", item.Ean);
        Assert.Equal("99999999", item.NCM);
    }

    [Fact]
    public void Produto_ausente_do_catalogo_deixa_o_item_do_ERP_como_veio()
    {
        var erp = Erp(new ItemMovimentacaoErpDto { CodigoProduto = "P999", Quantidade = 3m });

        var r = NormalizadorErp.Normalizar(Nota(), erp, new[] { Prod("P001", "7899259880005") });

        Assert.Equal(string.Empty, r.Erp.Movimentacoes.Single().Itens.Single().Ean);
    }

    // ---------- conversão de unidade da nota ----------

    [Fact]
    public void Item_da_nota_em_caixa_vira_unidades_do_estoque_pelo_fator()
    {
        // 2 CX a 120,00 = 240,00  ->  12 UN a 20,00
        var nota = Nota(ItemXml("7899259880005", "CX", 2m, 120m, 240m));

        var r = NormalizadorErp.Normalizar(nota, Erp(), new[] { Prod("P001", "7899259880005") });

        var item = r.Nota.Itens.Single();
        Assert.Equal("UN", item.Unidade);
        Assert.Equal(12m, item.Quantidade);
        Assert.Equal(20m, item.ValorUnitario);
        Assert.Equal(240m, item.ValorTotal);
        Assert.Empty(r.Pendencias);
    }

    [Fact]
    public void Item_da_nota_ja_em_unidade_de_estoque_nao_e_alterado()
    {
        var nota = Nota(ItemXml("7899259880005", "UN", 12m, 20m, 240m));

        var r = NormalizadorErp.Normalizar(nota, Erp(), new[] { Prod("P001", "7899259880005") });

        Assert.Same(nota.Itens.Single(), r.Nota.Itens.Single());
        Assert.Empty(r.Pendencias);
    }

    [Fact]
    public void Unidade_sem_fator_conhecido_gera_pendencia_e_nao_converte()
    {
        var nota = Nota(ItemXml("7899259880005", "KG", 2m, 10m, 20m));

        var r = NormalizadorErp.Normalizar(nota, Erp(), new[] { Prod("P001", "7899259880005") });

        var pend = Assert.Single(r.Pendencias);
        Assert.Equal(TiposPendencia.UnidadeSemFator, pend.Tipo);
        Assert.Equal("KG", r.Nota.Itens.Single().Unidade);
        Assert.Equal(2m, r.Nota.Itens.Single().Quantidade);
    }

    [Fact]
    public void Fator_zero_nao_converte_nem_divide_por_zero()
    {
        var nota = Nota(ItemXml("7899259880005", "CX", 2m, 120m, 240m));

        var r = NormalizadorErp.Normalizar(nota, Erp(), new[] { Prod("P001", "7899259880005", fator: 0m) });

        Assert.Equal(TiposPendencia.UnidadeSemFator, Assert.Single(r.Pendencias).Tipo);
        Assert.Equal("CX", r.Nota.Itens.Single().Unidade);
    }

    [Fact]
    public void Ean_fora_do_catalogo_gera_pendencia_de_produto_nao_cadastrado()
    {
        var nota = Nota(ItemXml("7890000000000", "CX", 1m, 10m, 10m, n: 7));

        var r = NormalizadorErp.Normalizar(nota, Erp(), new[] { Prod("P001", "7899259880005") });

        var pend = Assert.Single(r.Pendencias);
        Assert.Equal(TiposPendencia.ProdutoNaoCadastrado, pend.Tipo);
        Assert.Equal(7, pend.NumeroItem);
    }

    [Fact]
    public void Ean_repetido_no_catalogo_e_ambiguo_e_nao_escolhe_produto_ao_acaso()
    {
        var nota = Nota(ItemXml("7899259880005", "CX", 1m, 10m, 10m));
        var catalogo = new[] { Prod("P001", "7899259880005"), Prod("P002", "7899259880005") };

        var r = NormalizadorErp.Normalizar(nota, Erp(), catalogo);

        Assert.Equal(TiposPendencia.ProdutoNaoCadastrado, Assert.Single(r.Pendencias).Tipo);
    }

    [Fact]
    public void Normalizar_nao_altera_os_objetos_recebidos()
    {
        var nota = Nota(ItemXml("7899259880005", "CX", 2m, 120m, 240m));
        var erp = Erp(new ItemMovimentacaoErpDto { CodigoProduto = "P001" });

        NormalizadorErp.Normalizar(nota, erp, new[] { Prod("P001", "7899259880005") });

        Assert.Equal("CX", nota.Itens.Single().Unidade);
        Assert.Equal(2m, nota.Itens.Single().Quantidade);
        Assert.Equal(string.Empty, erp.Movimentacoes.Single().Itens.Single().Ean);
    }

    // ---------- de ponta a ponta: nota em CX x ERP em UN ----------

    [Fact]
    public void Compra_em_caixa_contra_ERP_em_unidade_nao_gera_divergencia_depois_de_normalizar()
    {
        var nota = Nota(ItemXml("7899259880005", "CX", 2m, 120m, 240m));
        var erp = Erp(new ItemMovimentacaoErpDto
        {
            CodigoProduto = "P001",
            Quantidade = 12m,
            Unidade = "UN",
            ValorUnitario = 20m,
            ValorTotal = 240m
        });

        var n = NormalizadorErp.Normalizar(nota, erp, new[] { Prod("P001", "7899259880005") });
        var analise = Novo().Analisar(n.Nota, n.Erp, ncmVemDoCadastro: true);

        Assert.Empty(analise.Divergencias);
    }

    [Fact]
    public void Quantidade_diferente_no_ERP_e_detectada_depois_de_normalizar()
    {
        var nota = Nota(ItemXml("7899259880005", "CX", 2m, 120m, 240m));
        var erp = Erp(new ItemMovimentacaoErpDto
        {
            CodigoProduto = "P001",
            Quantidade = 10m,
            Unidade = "UN",
            ValorUnitario = 20m,
            ValorTotal = 200m
        });

        var n = NormalizadorErp.Normalizar(nota, erp, new[] { Prod("P001", "7899259880005") });
        var analise = Novo().Analisar(n.Nota, n.Erp, ncmVemDoCadastro: true);

        Assert.NotEmpty(analise.Divergencias);
    }

    // ---------- NCM vem do cadastro ----------

    [Fact]
    public void Divergencia_de_NCM_com_NCM_vindo_do_cadastro_nao_e_corrigivel_no_lancamento()
    {
        var nota = Nota(new ItemNotaFiscalDto
        {
            NumeroItem = 1,
            Ean = "7899259880005",
            NCM = "10063021",
            Unidade = "UN",
            Quantidade = 10m,
            ValorUnitario = 10m,
            ValorTotal = 100m
        });
        var erp = Erp(new ItemMovimentacaoErpDto
        {
            Ean = "7899259880005",
            NCM = "99999999",
            Unidade = "UN",
            Quantidade = 10m,
            ValorUnitario = 10m,
            ValorTotal = 100m
        });

        var analise = Novo().Analisar(nota, erp, ncmVemDoCadastro: true);

        var d = Assert.Single(analise.Divergencias);
        Assert.Equal(MotivosSemCorrecao.NcmDoCadastro, d.MotivoSemCorrecao);
    }

    private static AnalisadorDocumento Novo() =>
      new(new ConciliacaoEngine(new IConciliacaoRegra[]
      {
          new QuantidadeRegra(),
          new ValorUnitarioRegra(),
          new NcmRegra(),
          new CfopRegra(),
          new UnidadeMedidaRegra()
      }, new CalculadoraImpactoService()));


}
