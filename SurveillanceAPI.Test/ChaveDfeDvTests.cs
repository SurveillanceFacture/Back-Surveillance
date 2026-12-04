using SurveillanceAPI.Applications.Correcao;
using Xunit;

namespace SurveillanceAPI.Test;

public class ChaveDfeDvTests
{
    [Theory]
    [InlineData("35260747294055000115550010000500011680150661")]   // NF-e 50001 do kit
    [InlineData("35260768976846000103550010000500091024968303")]   // NF-e 50009 do kit
    [InlineData("35260797880932000299650010000010191038321996")]   // NFC-e do evento de cancelamento
    public void Chaves_reais_do_kit_passam(string chave) => Assert.True(ChaveDfe.DvConfere(chave));

    [Theory]
    [InlineData("35260747294055000115550010000500011680150662")]   // último dígito trocado
    [InlineData("35260747994055000115550010000500011680150661")]   // dígito do meio trocado
    [InlineData("35260847294055000115550010000500281932149133")]   // ENTRADA L01-000834 do ERP de agosto
    public void Chaves_com_digito_errado_falham(string chave) => Assert.False(ChaveDfe.DvConfere(chave));

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("3526074729405500011555001000050001168015066")]    // 43 posições
    public void Formato_invalido_nunca_confere(string chave) => Assert.False(ChaveDfe.DvConfere(chave));
}