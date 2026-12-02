using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Dto.ApiUpload.XML;
using Xunit;

namespace SurveillanceAPI.Test;

public class RegistroFiscalTests
{
    private static readonly ProdutoCatalogo Arroz = new("P001", "7899259880005", "10063021", "UN", "CX", 6m);

    private static Dictionary<string, ProdutoCatalogo> Catalogo() => RegistroFiscal.PorEan(new[] { Arroz });

    private static ItemNotaFiscalDto Item(string ean, string unidade, decimal qtd) => new()
    {
        NumeroItem = 1, Ean = ean, Unidade = unidade, Quantidade = qtd
    };

    [Fact]
    public void Unidade_de_estoque_vale_como_esta()
    {
        var (qtd, codigo) = RegistroFiscal.QuantidadeEstoque(Item("7899259880005", "UN", 4m), Catalogo());

        Assert.Equal(4m, qtd);
        Assert.Equal("P001", codigo);
    }

    [Fact]
    public void Caixa_multiplica_pelo_fator()
    {
        var (qtd, _) = RegistroFiscal.QuantidadeEstoque(Item("7899259880005", "cx", 5m), Catalogo());

        Assert.Equal(30m, qtd);
    }

    [Fact]
    public void Unidade_desconhecida_nao_converte_mas_acha_o_produto()
    {
        var (qtd, codigo) = RegistroFiscal.QuantidadeEstoque(Item("7899259880005", "KG", 5m), Catalogo());

        Assert.Null(qtd);
        Assert.Equal("P001", codigo);
    }

    [Fact]
    public void Ean_fora_do_catalogo_nao_converte()
    {
        var (qtd, codigo) = RegistroFiscal.QuantidadeEstoque(Item("0000000000000", "UN", 1m), Catalogo());

        Assert.Null(qtd);
        Assert.Null(codigo);
    }

    [Fact]
    public void Competencia_usa_o_fuso_do_proprio_xml()
    {
        var emissao = new DateTimeOffset(2026, 7, 31, 23, 30, 0, TimeSpan.FromHours(-3));

        Assert.Equal("2026-07", RegistroFiscal.Competencia(emissao));
    }

    [Fact]
    public void Nota_cancelada_por_evento_mantem_os_dados_e_vira_nao_autorizada()
    {
        var nota = new SurveillanceAPI.Dto.ApiUpload.Xml.NotaFiscalDto
        {
            ChaveAcesso = new string('1', 44), NumeroNota = 7, ValorTotal = 10m, Modelo = 65,
            CnpjEmitente = "97880932000299"
        };

        var cancelada = nota.ComoCancelada();

        Assert.True(cancelada.NaoAutorizada);
        Assert.Equal(7, cancelada.NumeroNota);
        Assert.Equal(65, cancelada.Modelo);
        Assert.Equal("97880932000299", cancelada.CnpjDaLoja);
    }
}