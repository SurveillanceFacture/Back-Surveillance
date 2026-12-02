using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Upload;

public static class NfeXmlParser
{
    private const int LimiteCaracteres = 5_000_000;

    public static NotaFiscalDto Ler(string xml) =>
        Ler(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

    public static NotaFiscalDto Ler(Stream conteudo)
    {
        XDocument documento;
        try
        {
            var configuracao = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = LimiteCaracteres
            };
            using var leitor = XmlReader.Create(conteudo, configuracao);
            documento = XDocument.Load(leitor);
        }
        catch (XmlException)
        {
            throw new DomainException("O arquivo não é um XML válido.");
        }

        return Converter(documento);
    }

    private static NotaFiscalDto Converter(XDocument documento)
    {
        var raiz = documento.Root ?? throw new DomainException("O arquivo XML está vazio.");

        var inf = Achar(raiz, "infNFe");
        if (inf is null)
        {
            throw new DomainException(Achar(raiz, "infEvento") is not null
                ? "Este arquivo é um evento fiscal (por exemplo, cancelamento), não uma NF-e."
                : "Este arquivo não é uma NF-e: o elemento infNFe não foi encontrado.");
        }

        var chave = LerChave(inf);
        var statusProtocolo = ValidarProtocolo(raiz, chave);

        var ide = Filho(inf, "ide");
        var modelo = Texto(ide, "mod");
        if (modelo is not ("55" or "65"))
        {
            throw new DomainException(
                $"Só NF-e (modelo 55) e NFC-e (modelo 65) são aceitas; este arquivo é modelo {(modelo.Length == 0 ? "desconhecido" : Limitar(modelo))}.");
        }

        var ehNfce = modelo == "65";

        var emitente = Filho(inf, "emit");
        var destinatario = Filho(inf, "dest");

        var cnpjEmitente = Texto(emitente, "CNPJ");
        if (cnpjEmitente.Length == 0) throw new DomainException("A nota não informa o CNPJ do emitente.");

        var cnpjDestinatario = Texto(destinatario, "CNPJ");
        if (cnpjDestinatario.Length == 0 && !ehNfce)
            throw new DomainException("A nota não informa o CNPJ do destinatário.");

        var itens = new List<ItemNotaFiscalDto>();
        foreach (var det in inf.Elements().Where(e => e.Name.LocalName == "det"))
        {
            var produto = Filho(det, "prod") ?? throw new DomainException("Há um item sem o grupo prod.");
            itens.Add(new ItemNotaFiscalDto
            {
                NumeroItem = Inteiro((string?)det.Attribute("nItem") ?? string.Empty, "nItem"),
                CodigoProduto = Texto(produto, "cProd"),
                Ean = Texto(produto, "cEAN"),
                NCM = Texto(produto, "NCM"),
                CFOP = Texto(produto, "CFOP"),
                Descricao = Texto(produto, "xProd"),
                Unidade = Texto(produto, "uCom"),
                Quantidade = Decimal(Texto(produto, "qCom"), "qCom"),
                ValorUnitario = Decimal(Texto(produto, "vUnCom"), "vUnCom"),
                ValorTotal = Decimal(Texto(produto, "vProd"), "vProd")
            });
        }

        if (itens.Count == 0) throw new DomainException("A nota não tem itens.");

        var nomeEmitente = Texto(emitente, "xNome");
        var totais = Filho(Filho(inf, "total"), "ICMSTot");

        return new NotaFiscalDto
        {
            ChaveAcesso = chave,
            Modelo = int.Parse(modelo, CultureInfo.InvariantCulture),
            NumeroNota = Inteiro(Texto(ide, "nNF"), "nNF"),
            Serie = Inteiro(Texto(ide, "serie"), "serie"),
            DataEmissao = Data(Texto(ide, "dhEmi"), "dhEmi"),
            CnpjEmitente = cnpjEmitente,
            NomeEmitente = nomeEmitente.Length == 0 ? null : nomeEmitente,
            CnpjDestinatario = cnpjDestinatario,
            ValorTotal = Decimal(Texto(totais, "vNF"), "vNF"),
            StatusProtocolo = statusProtocolo,
            NaoAutorizada = statusProtocolo is not null && statusProtocolo is not ("100" or "150"),
            Itens = itens
        };
    }

    private static string LerChave(XElement inf)
    {
        var id = ((string?)inf.Attribute("Id") ?? string.Empty).Trim();
        if (id.StartsWith("NFe", StringComparison.OrdinalIgnoreCase)) id = id[3..];

        var chave = ChaveDfe.Normalizar(id);
        if (!ChaveDfe.Valida(chave))
            throw new DomainException("A chave de acesso do XML é inválida (formato).");
        if (!ChaveDfe.DvConfere(chave))
            throw new DomainException("A chave de acesso do XML é inválida (dígito verificador não confere).");

        return chave;
    }

    private static readonly HashSet<string> StatusAceitos =
        new(StringComparer.Ordinal) { "100", "150", "101", "110", "301", "302", "303" };

    private static string? ValidarProtocolo(XElement raiz, string chave)
    {
        var protocolo = Achar(raiz, "infProt");
        if (protocolo is null) return null;

        var status = Texto(protocolo, "cStat");
        if (!StatusAceitos.Contains(status))
            throw new DomainException($"O status do protocolo da nota não é reconhecido (cStat {Limitar(status)}).");

        var chaveProtocolo = ChaveDfe.Normalizar(Texto(protocolo, "chNFe"));
        if (chaveProtocolo.Length > 0 && chaveProtocolo != chave)
            throw new DomainException("A chave do protocolo de autorização não confere com a chave da nota.");

        return status;
    }

    private static XElement? Filho(XElement? pai, string nome) =>
        pai?.Elements().FirstOrDefault(e => e.Name.LocalName == nome);

    private static XElement? Achar(XElement raiz, string nome) =>
        raiz.DescendantsAndSelf().FirstOrDefault(e => e.Name.LocalName == nome);

    private static string Texto(XElement? pai, string nome) => Filho(pai, nome)?.Value.Trim() ?? string.Empty;

    private static int Inteiro(string texto, string campo) =>
        int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : throw new DomainException($"Campo {campo} inválido: '{Limitar(texto)}'.");

    private static decimal Decimal(string texto, string campo) =>
        decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var valor)
            ? valor
            : throw new DomainException($"Campo {campo} inválido: '{Limitar(texto)}'.");

    private static DateTimeOffset Data(string texto, string campo) =>
        DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var valor)
            ? valor
            : throw new DomainException($"Campo {campo} inválido: '{Limitar(texto)}'.");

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
