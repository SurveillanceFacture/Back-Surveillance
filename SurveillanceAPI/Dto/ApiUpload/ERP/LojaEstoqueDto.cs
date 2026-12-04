using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP;

public class LojaEstoqueDto
{
    [JsonPropertyName("loja")]
    public string Loja { get; init; } = string.Empty;
    [JsonPropertyName("itens")]
    public List<ItemEstoqueDto> Itens { get; init; } = new();
}