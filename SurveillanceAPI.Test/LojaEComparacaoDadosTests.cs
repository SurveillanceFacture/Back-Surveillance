using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;
using Xunit;

namespace SurveillanceAPI.Test;

public class LojaEComparacaoDadosTests
{
    private static Loja NovaLoja() =>
        new("Loja Teste", "11222333000181", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Localizacao_e_normalizada_e_uf_vai_para_maiuscula()
    {
        var loja = NovaLoja();

        loja.DefinirLocalizacao("  Bom Preço ", " São Paulo ", "sp");

        Assert.Equal("Bom Preço", loja.Rede);
        Assert.Equal("São Paulo", loja.Cidade);
        Assert.Equal("SP", loja.Uf);
    }

    [Fact]
    public void Localizacao_vazia_vira_nula()
    {
        var loja = NovaLoja();
        loja.DefinirLocalizacao("Rede", "Cidade", "SP");

        loja.DefinirLocalizacao("  ", null, "");

        Assert.Null(loja.Rede);
        Assert.Null(loja.Cidade);
        Assert.Null(loja.Uf);
    }

    [Theory]
    [InlineData("XX")]
    [InlineData("S")]
    [InlineData("SPP")]
    public void Uf_invalida_lanca_erro_de_dominio(string uf)
    {
        var loja = NovaLoja();

        Assert.Throws<DomainException>(() => loja.DefinirLocalizacao(null, null, uf));
    }

    [Fact]
    public void Localizacao_invalida_nao_altera_o_que_ja_estava_gravado()
    {
        var loja = NovaLoja();
        loja.DefinirLocalizacao("Rede A", "Campinas", "SP");

        Assert.Throws<DomainException>(() => loja.DefinirLocalizacao("Rede B", "Outra", "XX"));

        Assert.Equal("Rede A", loja.Rede);
        Assert.Equal("SP", loja.Uf);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1_000_001)]
    public void Meta_fora_do_intervalo_lanca_erro_de_dominio(int meta)
    {
        var loja = NovaLoja();

        Assert.Throws<DomainException>(() => loja.DefinirMeta(meta));
    }

    [Fact]
    public void Meta_aceita_valor_e_aceita_limpar()
    {
        var loja = NovaLoja();

        loja.DefinirMeta(1600);
        Assert.Equal(1600, loja.MetaMensalNotas);

        loja.DefinirMeta(null);
        Assert.Null(loja.MetaMensalNotas);
    }

    [Fact]
    public void Comparacao_guarda_o_nome_do_emitente_sem_espacos()
    {
        var c = new Comparacao(Guid.NewGuid(), Guid.NewGuid(), new string('1', 44), "hash-xml",
            nomeEmitente: "  ACME Distribuidora S/A  ");

        Assert.Equal("ACME Distribuidora S/A", c.NomeEmitente);
    }

    [Fact]
    public void Comparacao_corta_nome_do_emitente_acima_de_150_caracteres()
    {
        var c = new Comparacao(Guid.NewGuid(), Guid.NewGuid(), new string('1', 44), "hash-xml",
            nomeEmitente: new string('A', 200));

        Assert.Equal(150, c.NomeEmitente!.Length);
    }

    [Fact]
    public void Comparacao_sem_nome_do_emitente_fica_nula()
    {
        var c = new Comparacao(Guid.NewGuid(), Guid.NewGuid(), new string('1', 44), "hash-xml");

        Assert.Null(c.NomeEmitente);
    }
}
