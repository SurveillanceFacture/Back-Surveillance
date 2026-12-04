using System.Globalization;
using System.Text;
using System.Xml.Linq;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Upload;

public sealed record EventoFiscalLido(
    string Chave, string TipoEvento, DateTimeOffset DataEvento, string? Protocolo, string? CStat);


public static class EventoXmlParser
{
    private static readonly HashSet<string> StatusAceitos = new(StringComparer.Ordinal) { "135", "136", "155" };

    public static EventoFiscalLido Converter(XDocument documento)
    {
        var raiz = documento.Root ?? throw new DomainException("O arquivo XML está vazio.");

        var evento = raiz.DescendantsAndSelf().FirstOrDefault(e => e.Name.LocalName == "evento");
        var inf = Filho(evento, "infEvento")
                  ?? throw new DomainException("O evento não tem o grupo infEvento.");

        var chave = ChaveDfe.Normalizar(Texto(inf, "chNFe"));
        if (!ChaveDfe.Valida(chave))
            throw new DomainException("A chave de acesso do evento é inválida (formato).");

        var tipo = Texto(inf, "tpEvento");
        if (tipo.Length != 6 || !tipo.All(char.IsAsciiDigit))
            throw new DomainException($"Tipo de evento inválido: '{Limitar(tipo)}'.");

        if (!DateTimeOffset.TryParse(Texto(inf, "dhEvento"), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var data))
            throw new DomainException("A data do evento (dhEvento) é inválida.");

        var retorno = raiz.DescendantsAndSelf().FirstOrDefault(e => e.Name.LocalName == "retEvento");
        var infRetorno = Filho(retorno, "infEvento");

        var cStat = Texto(infRetorno, "cStat");
        if (cStat.Length > 0 && !StatusAceitos.Contains(cStat))
            throw new DomainException($"O evento não foi aceito pela SEFAZ (cStat {Limitar(cStat)}).");

        var protocolo = Texto(infRetorno, "nProt");

        return new EventoFiscalLido(
            chave, tipo, data,
            protocolo.Length == 0 ? null : Limitar(protocolo),
            cStat.Length == 0 ? null : cStat);
    }

    private static XElement? Filho(XElement? pai, string nome) =>
        pai?.Elements().FirstOrDefault(e => e.Name.LocalName == nome);

    private static string Texto(XElement? pai, string nome) => Filho(pai, nome)?.Value.Trim() ?? string.Empty;

    private static string Limitar(string texto)
    {
        var sb = new StringBuilder();
        foreach (var c in texto)
        {
            if (sb.Length >= 30) break;
            if (!char.IsControl(c)) sb.Append(c);
        }
        return sb.ToString();
    }
}