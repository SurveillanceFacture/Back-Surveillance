using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP;

public class EstoqueInicialDto
{
    [JsonPropertyName("data_referencia")]
    public DateOnly DataReferencia { get; init; }
    [JsonPropertyName("unidade")]
    public string Unidade { get; init; } = string.Empty;
    [JsonPropertyName("lojas")]
    public List<LojaEstoqueDto> Lojas { get; init; } = new();
}