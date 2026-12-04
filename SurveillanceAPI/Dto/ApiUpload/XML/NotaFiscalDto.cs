using SurveillanceAPI.Dto.ApiUpload.XML;
using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.Xml;

public class NotaFiscalDto
{
    [JsonPropertyName("chave_acesso")]
    public string ChaveAcesso { get; init; } = string.Empty;

    [JsonPropertyName("numero_nota")]
    public int NumeroNota { get; init; } 

    [JsonPropertyName("serie")]
    public int Serie { get; init; }

    [JsonPropertyName("tipo_operacao")]
    public string TipoOperacao { get; init; } = string.Empty;

    [JsonPropertyName("data_emissao")]
    public DateTimeOffset DataEmissao { get; init; } 

    [JsonPropertyName("cnpj_emitente")]
    public string CnpjEmitente { get; init; } = string.Empty; 
    
    [JsonPropertyName("nome_emitente")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? NomeEmitente { get; init; }

    [JsonPropertyName("cnpj_destinatario")]
    public string CnpjDestinatario { get; init; } = string.Empty;

    [JsonPropertyName("modelo")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Modelo { get; init; }

    [JsonIgnore]
    public string CnpjDaLoja => Modelo == 65 ? CnpjEmitente : CnpjDestinatario; 

    [JsonIgnore]
    public bool NaoAutorizada { get; init; }

    [JsonIgnore]
    public string? StatusProtocolo { get; init; }
    
    [JsonIgnore]
    public bool ChaveInvalida { get; init; }

    [JsonPropertyName("valor_total")]
    public decimal ValorTotal { get; init; } 

    [JsonPropertyName("itens")]
    public List<ItemNotaFiscalDto> Itens { get; init; } = new();
    public NotaFiscalDto ComoCancelada() => new()
    {
        ChaveAcesso = ChaveAcesso,
        NumeroNota = NumeroNota,
        Serie = Serie,
        DataEmissao = DataEmissao,
        CnpjEmitente = CnpjEmitente,
        NomeEmitente = NomeEmitente,
        CnpjDestinatario = CnpjDestinatario,
        Modelo = Modelo,
        ChaveInvalida = ChaveInvalida,
        NaoAutorizada = true,
        StatusProtocolo = "101",
        ValorTotal = ValorTotal,
        Itens = Itens
    };
}