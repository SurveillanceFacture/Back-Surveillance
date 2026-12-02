using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Exceptions;
using Xunit;

namespace SurveillanceAPI.Test;

public class EventoXmlParserTests
{
    private const string Chave = "35260797880932000299650010000010191038321996";

    // Evento real do kit.
    private const string Cancelamento = """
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

    private static EventoFiscalLido Ler(string xml)
    {
        using var s = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml));
        return EventoXmlParser.Converter(NfeXmlParser.Carregar(s));
    }

    [Fact]
    public void Le_o_cancelamento_real()
    {
        var e = Ler(Cancelamento);

        Assert.Equal(Chave, e.Chave);
        Assert.Equal("110111", e.TipoEvento);
        Assert.Equal("135", e.CStat);
        Assert.Null(e.Protocolo);
        Assert.Equal(new DateTime(2026, 7, 2, 19, 58, 0), e.DataEvento.DateTime);
    }

    [Fact]
    public void Classifica_evento_nota_e_desconhecido()
    {
        using var ev = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Cancelamento));
        Assert.Equal(NfeXmlParser.TipoDocumentoXml.Evento, NfeXmlParser.Classificar(NfeXmlParser.Carregar(ev)));

        using var outro = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<x/>"));
        Assert.Equal(NfeXmlParser.TipoDocumentoXml.Desconhecido, NfeXmlParser.Classificar(NfeXmlParser.Carregar(outro)));
    }

    [Fact]
    public void Recusa_evento_rejeitado_pela_sefaz()
    {
        var xml = Cancelamento.Replace("<cStat>135</cStat>", "<cStat>573</cStat>");

        var ex = Assert.Throws<DomainException>(() => Ler(xml));
        Assert.Contains("573", ex.Message);
    }

    [Fact]
    public void Recusa_chave_mal_formada()
    {
        var xml = Cancelamento.Replace(Chave, "123");

        Assert.Throws<DomainException>(() => Ler(xml));
    }

    [Fact]
    public void Aceita_evento_sem_retorno_da_sefaz()
    {
        var xml = Cancelamento.Replace("<cStat>135</cStat>", "");

        Assert.Null(Ler(xml).CStat);
    }
}