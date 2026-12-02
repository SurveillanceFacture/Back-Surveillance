using System.Xml;
using System.Xml.Linq;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Exceptions;
using Xunit;

namespace SurveillanceAPI.Test;

// Os quatro XMLs abaixo são arquivos reais do kit de dados (fictícios), copiados sem alteração.
public class NfeXmlParserTests
{
    private const string Chave50001 = "35260747294055000115550010000500011680150661";
    private const string Chave50001DvErrado = "35260747294055000115550010000500011680150662";

    private const string Nota50001 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <nfeProc versao="4.00">
          <NFe>
            <infNFe Id="NFe35260747294055000115550010000500011680150661" versao="4.00">
              <ide>
                <cUF>35</cUF>
                <mod>55</mod>
                <serie>1</serie>
                <nNF>50001</nNF>
                <dhEmi>2026-07-06T07:50:00-03:00</dhEmi>
                <tpNF>1</tpNF>
              </ide>
              <emit>
                <CNPJ>47294055000115</CNPJ>
                <xNome>Laticínios Vale Verde S.A.</xNome>
              </emit>
              <dest>
                <CNPJ>97880932000108</CNPJ>
                <xNome>Bom Preço — Centro</xNome>
              </dest>
              <det nItem="1">
                <prod>
                  <cProd>F01715</cProd>
                  <cEAN>7899422034075</cEAN>
                  <xProd>QUEIJO MUSSARELA FATIADO FAZENDA FELIZ 150G</xProd>
                  <NCM>04069090</NCM>
                  <CFOP>5102</CFOP>
                  <uCom>CX</uCom>
                  <qCom>5.0000</qCom>
                  <vUnCom>78.03</vUnCom>
                  <vProd>390.15</vProd>
                </prod>
              </det>
              <total>
                <ICMSTot>
                  <vProd>390.15</vProd>
                  <vNF>390.15</vNF>
                </ICMSTot>
              </total>
            </infNFe>
          </NFe>
          <protNFe>
            <infProt>
              <chNFe>35260747294055000115550010000500011680150661</chNFe>
              <cStat>100</cStat>
              <xMotivo>Autorizado o uso da NF-e</xMotivo>
            </infProt>
          </protNFe>
        </nfeProc>
        """;

    private const string NotaCasaLimpa50009 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <nfeProc versao="4.00">
          <NFe>
            <infNFe Id="NFe35260768976846000103550010000500091024968303" versao="4.00">
              <ide>
                <cUF>35</cUF>
                <mod>55</mod>
                <serie>1</serie>
                <nNF>50009</nNF>
                <dhEmi>2026-07-09T06:09:00-03:00</dhEmi>
                <tpNF>1</tpNF>
              </ide>
              <emit>
                <CNPJ>68976846000103</CNPJ>
                <xNome>Casa Limpa Distribuição Ltda</xNome>
              </emit>
              <dest>
                <CNPJ>97880932000108</CNPJ>
                <xNome>Bom Preço — Centro</xNome>
              </dest>
              <det nItem="1">
                <prod>
                  <cProd>F02903</cProd>
                  <cEAN>7899633136179</cEAN>
                  <xProd>CREME DENTAL SORRISO 90G</xProd>
                  <NCM>33061000</NCM>
                  <CFOP>5102</CFOP>
                  <uCom>CX</uCom>
                  <qCom>3.0000</qCom>
                  <vUnCom>35.00</vUnCom>
                  <vProd>105.00</vProd>
                </prod>
              </det>
              <total>
                <ICMSTot>
                  <vProd>105.00</vProd>
                  <vNF>105.00</vNF>
                </ICMSTot>
              </total>
            </infNFe>
          </NFe>
          <protNFe>
            <infProt>
              <chNFe>35260768976846000103550010000500091024968303</chNFe>
              <cStat>100</cStat>
              <xMotivo>Autorizado o uso da NF-e</xMotivo>
            </infProt>
          </protNFe>
        </nfeProc>
        """;

    private const string EventoCancelamento = """
        <?xml version="1.0" encoding="UTF-8"?>
        <procEventoNFe versao="1.00">
          <evento>
            <infEvento Id="ID1101113526079788093200029965001000001019103832199601">
              <tpEvento>110111</tpEvento>
              <descEvento>Cancelamento</descEvento>
              <CNPJ>97880932000299</CNPJ>
              <chNFe>35260797880932000299650010000010191038321996</chNFe>
              <dhEvento>2026-07-02T19:58:00-03:00</dhEvento>
              <xJust>Cancelamento solicitado pelo cliente no caixa</xJust>
            </infEvento>
          </evento>
          <retEvento>
            <infEvento>
              <cStat>135</cStat>
              <xMotivo>Evento registrado e vinculado a NF-e</xMotivo>
            </infEvento>
          </retEvento>
        </procEventoNFe>
        """;

    private const string Nfce1326 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <nfeProc versao="4.00">
          <NFe>
            <infNFe Id="NFe35260797880932000108650010000013261766026058" versao="4.00">
              <ide>
                <cUF>35</cUF>
                <mod>65</mod>
                <serie>1</serie>
                <nNF>1326</nNF>
                <dhEmi>2026-07-20T15:33:49-03:00</dhEmi>
                <tpNF>1</tpNF>
              </ide>
              <emit>
                <CNPJ>97880932000108</CNPJ>
                <xNome>Bom Preço — Centro</xNome>
              </emit>
              <det nItem="1">
                <prod>
                  <cProd>P014</cProd>
                  <cEAN>7899758880735</cEAN>
                  <xProd>Leite UHT Desnatado Fazenda Feliz 1L</xProd>
                  <NCM>04011010</NCM>
                  <CFOP>5102</CFOP>
                  <uCom>UN</uCom>
                  <qCom>2.0000</qCom>
                  <vUnCom>5.39</vUnCom>
                  <vProd>10.78</vProd>
                </prod>
              </det>
              <total>
                <ICMSTot>
                  <vProd>10.78</vProd>
                  <vNF>10.78</vNF>
                </ICMSTot>
              </total>
            </infNFe>
          </NFe>
          <protNFe>
            <infProt>
              <chNFe>35260797880932000108650010000013261766026058</chNFe>
              <cStat>100</cStat>
              <xMotivo>Autorizado o uso da NF-e</xMotivo>
            </infProt>
          </protNFe>
        </nfeProc>
        """;

    // ---------- leitura de notas reais ----------

    [Fact]
    public void Le_a_nota_50001_do_kit_com_todos_os_campos()
    {
        var n = NfeXmlParser.Ler(Nota50001);

        Assert.Equal(Chave50001, n.ChaveAcesso);
        Assert.Equal(50001, n.NumeroNota);
        Assert.Equal(1, n.Serie);
        Assert.Equal(new DateTimeOffset(2026, 7, 6, 7, 50, 0, TimeSpan.FromHours(-3)), n.DataEmissao);
        Assert.Equal("47294055000115", n.CnpjEmitente);
        Assert.Equal("Laticínios Vale Verde S.A.", n.NomeEmitente);
        Assert.Equal("97880932000108", n.CnpjDestinatario);
        Assert.Equal(390.15m, n.ValorTotal);

        var item = Assert.Single(n.Itens);
        Assert.Equal(1, item.NumeroItem);
        Assert.Equal("F01715", item.CodigoProduto);
        Assert.Equal("7899422034075", item.Ean);
        Assert.Equal("04069090", item.NCM);
        Assert.Equal("5102", item.CFOP);
        Assert.Equal("CX", item.Unidade);
        Assert.Equal(5m, item.Quantidade);
        Assert.Equal(78.03m, item.ValorUnitario);
        Assert.Equal(390.15m, item.ValorTotal);
    }

    [Fact]
    public void Le_a_nota_50009_da_Casa_Limpa()
    {
        var n = NfeXmlParser.Ler(NotaCasaLimpa50009);

        Assert.Equal("35260768976846000103550010000500091024968303", n.ChaveAcesso);
        Assert.Equal(50009, n.NumeroNota);
        Assert.Equal("68976846000103", n.CnpjEmitente);

        var item = Assert.Single(n.Itens);
        Assert.Equal("7899633136179", item.Ean);
        Assert.Equal(3m, item.Quantidade);
        Assert.Equal(35.00m, item.ValorUnitario);
        Assert.Equal(105.00m, item.ValorTotal);
    }

    [Fact]
    public void Aceita_o_namespace_oficial_da_NFe()
    {
        var xml = Nota50001.Replace("<nfeProc versao=\"4.00\">",
            "<nfeProc xmlns=\"http://www.portalfiscal.inf.br/nfe\" versao=\"4.00\">");

        Assert.Equal(Chave50001, NfeXmlParser.Ler(xml).ChaveAcesso);
    }

    [Fact]
    public void Aceita_a_nota_sem_o_protocolo_de_autorizacao()
    {
        var doc = XDocument.Parse(Nota50001);
        doc.Descendants("protNFe").Remove();

        Assert.Equal(Chave50001, NfeXmlParser.Ler(doc.ToString()).ChaveAcesso);
    }

    [Fact]
    public void Mantem_o_SEM_GTIN_como_veio_para_o_analisador_decidir()
    {
        var xml = Nota50001.Replace("<cEAN>7899422034075</cEAN>", "<cEAN>SEM GTIN</cEAN>");

        Assert.Equal("SEM GTIN", NfeXmlParser.Ler(xml).Itens[0].Ean);
    }

    // ---------- arquivos que não devem entrar ----------

    [Theory]
    [InlineData("57")]
    [InlineData("58")]
    [InlineData("")]
    public void Rejeita_modelos_que_nao_sao_55_nem_65(string modelo)
    {
        var xml = Nota50001.Replace("<mod>55</mod>", $"<mod>{modelo}</mod>");

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(xml));
        Assert.Contains("modelo 55", ex.Message);
        Assert.Contains("modelo 65", ex.Message);
    }

    [Fact]
    public void Le_a_NFCe_1326_real_e_usa_o_emitente_como_loja()
    {
        var n = NfeXmlParser.Ler(Nfce1326);

        Assert.Equal(65, n.Modelo);
        Assert.Equal("35260797880932000108650010000013261766026058", n.ChaveAcesso);
        Assert.Equal(1326, n.NumeroNota);
        Assert.Equal("", n.CnpjDestinatario);
        Assert.Equal("97880932000108", n.CnpjEmitente);
        Assert.Equal("97880932000108", n.CnpjDaLoja);
        Assert.Equal(10.78m, n.ValorTotal);

        var item = Assert.Single(n.Itens);
        Assert.Equal("P014", item.CodigoProduto);      // numa venda o cProd é o código interno da loja
        Assert.Equal("7899758880735", item.Ean);
        Assert.Equal("UN", item.Unidade);
        Assert.Equal(2m, item.Quantidade);
        Assert.Equal(5.39m, item.ValorUnitario);
    }

    [Fact]
    public void NFe_modelo_55_usa_o_destinatario_como_loja()
    {
        var n = NfeXmlParser.Ler(Nota50001);

        Assert.Equal(55, n.Modelo);
        Assert.Equal("97880932000108", n.CnpjDaLoja);
    }

    [Fact]
    public void NFe_sem_destinatario_continua_sendo_rejeitada()
    {
        var doc = XDocument.Parse(Nota50001);
        doc.Descendants("dest").Remove();

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(doc.ToString()));
        Assert.Contains("destinatário", ex.Message);
    }

    [Fact]
    public void Rejeita_status_de_protocolo_desconhecido()
    {
        var xml = Nota50001.Replace("<cStat>100</cStat>", "<cStat>999</cStat>");

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(xml));
        Assert.Contains("não é reconhecido", ex.Message);
    }

    [Theory]
    [InlineData("101")]
    [InlineData("110")]
    [InlineData("301")]
    [InlineData("302")]
    [InlineData("303")]
    public void Nota_cancelada_ou_denegada_e_aceita_e_marcada_como_nao_autorizada(string status)
    {
        var xml = Nota50001.Replace("<cStat>100</cStat>", $"<cStat>{status}</cStat>");

        var nota = NfeXmlParser.Ler(xml);

        Assert.True(nota.NaoAutorizada);
        Assert.Equal(status, nota.StatusProtocolo);
    }

    [Theory]
    [InlineData("100")]
    [InlineData("150")]
    public void Nota_autorizada_nao_e_marcada(string status)
    {
        var xml = Nota50001.Replace("<cStat>100</cStat>", $"<cStat>{status}</cStat>");

        var nota = NfeXmlParser.Ler(xml);

        Assert.False(nota.NaoAutorizada);
        Assert.Equal(status, nota.StatusProtocolo);
    }

    [Fact]
    public void Rejeita_chave_do_protocolo_diferente_da_chave_da_nota()
    {
        var xml = Nota50001.Replace($"<chNFe>{Chave50001}</chNFe>", $"<chNFe>{Chave50001DvErrado}</chNFe>");

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(xml));
        Assert.Contains("protocolo", ex.Message);
    }
    
    [Fact]
    public void Aceita_chave_com_digito_verificador_errado_e_marca_a_nota()
    {
      var xml = Nota50001.Replace(Chave50001, Chave50001DvErrado);

      var nota = NfeXmlParser.Ler(xml);

      Assert.True(nota.ChaveInvalida);
      Assert.Equal(Chave50001DvErrado, nota.ChaveAcesso);
    }

    [Fact]
    public void Chave_correta_nao_e_marcada()
    {
      Assert.False(NfeXmlParser.Ler(Nota50001).ChaveInvalida);
    }

    [Fact]
    public void Rejeita_evento_de_cancelamento_com_mensagem_propria()
    {
        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(EventoCancelamento));

        Assert.Contains("evento", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Rejeita_texto_que_nao_e_xml()
    {
        Assert.Throws<DomainException>(() => NfeXmlParser.Ler("isto não é um xml"));
    }

    [Fact]
    public void Rejeita_XML_com_DTD_para_barrar_XXE()
    {
        const string xxe = "<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><nfeProc><NFe><infNFe Id=\"NFe1\">&e;</infNFe></NFe></nfeProc>";

        Assert.Throws<DomainException>(() => NfeXmlParser.Ler(xxe));
    }

    [Fact]
    public void Rejeita_valor_decimal_invalido_dizendo_qual_campo()
    {
        var xml = Nota50001.Replace("<vUnCom>78.03</vUnCom>", "<vUnCom>abc</vUnCom>");

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(xml));
        Assert.Contains("vUnCom", ex.Message);
    }

    [Fact]
    public void Rejeita_nota_sem_itens()
    {
        var doc = XDocument.Parse(Nota50001);
        doc.Descendants("det").Remove();

        var ex = Assert.Throws<DomainException>(() => NfeXmlParser.Ler(doc.ToString()));
        Assert.Contains("itens", ex.Message);
    }
}
