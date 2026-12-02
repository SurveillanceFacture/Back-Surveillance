using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Upload;

// Converte o XML de uma NF-e (modelo 55) ou NFC-e (65) no NotaFiscalDto usado pela conciliação.
// O XML vem de terceiros: DTD proibido (sem XXE), tamanho limitado e nenhum texto do arquivo é executado.
public static class NfeXmlParser
{
    private const int LimiteCaracteres = 5_000_000;

    public enum TipoDocumentoXml { Desconhecido, Nota, Evento }

    public static NotaFiscalDto Ler(string xml) =>
        Ler(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

    public static NotaFiscalDto Ler(Stream conteudo) => Converter(Carregar(conteudo));

    public static XDocument Carregar(Stream conteudo)
    {
        try
        {
            var configuracao = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = LimiteCaracteres
            };
            using var leitor = XmlReader.Create(conteudo, configuracao);
            return XDocument.Load(leitor);
        }
        catch (XmlException)
        {
            throw new DomainException("O arquivo não é um XML válido.");
        }
    }

    public static TipoDocumentoXml Classificar(XDocument documento)
    {
        var raiz = documento.Root;
        if (raiz is null) return TipoDocumentoXml.Desconhecido;
        if (Achar(raiz, "infNFe") is not null) return TipoDocumentoXml.Nota;
        if (Achar(raiz, "infEvento") is not null) return TipoDocumentoXml.Evento;
        return TipoDocumentoXml.Desconhecido;
    }

    // Chave lida só do atributo Id, sem validar nada: serve para contar cópias do mesmo XML no envio.
    public static string ChaveDoDocumento(XDocument documento)
    {
        var inf = documento.Root is null ? null : Achar(documento.Root, "infNFe");
        var id = ((string?)inf?.Attribute("Id") ?? string.Empty).Trim();
        if (id.StartsWith("NFe", StringComparison.OrdinalIgnoreCase)) id = id[3..];
        return ChaveDfe.Normalizar(id);
    }

    public static NotaFiscalDto Converter(XDocument documento)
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
        var chaveInvalida = !ChaveDfe.DvConfere(chave);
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
        // NFC-e é venda ao consumidor: normalmente não tem destinatário, e a loja é o emitente.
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
            ChaveInvalida = chaveInvalida,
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

    // Só o formato recusa. Dígito verificador errado é aceito e marcado (ChaveInvalida): é achado de auditoria.
    private static string LerChave(XElement inf)
    {
        var id = ((string?)inf.Attribute("Id") ?? string.Empty).Trim();
        if (id.StartsWith("NFe", StringComparison.OrdinalIgnoreCase)) id = id[3..];

        var chave = ChaveDfe.Normalizar(id);
        if (!ChaveDfe.Valida(chave))
            throw new DomainException("A chave de acesso do XML é inválida (formato).");

        return chave;
    }

    // Cancelada ou denegada não é erro do arquivo: é justamente o que o auditor quer ver se estiver lançada no ERP.
    // O parser aceita, marca a nota como NaoAutorizada e deixa a análise decidir. Qualquer outro status continua recusado.
    private static readonly HashSet<string> StatusAceitos =
        new(StringComparer.Ordinal) { "100", "150", "101", "110", "301", "302", "303" };

    // Sem protocolo a nota é aceita (sem o envelope); devolve o cStat do protocolo, ou nulo se não houver.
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

    // As tags do XML real podem ter namespace; comparar só o nome local funciona com e sem ele.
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

    // Texto vindo do arquivo que volta em mensagem de erro: curto e sem caracteres de controle.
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