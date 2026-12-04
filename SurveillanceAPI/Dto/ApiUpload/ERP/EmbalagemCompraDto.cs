using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP
{
    public class EmbalagemCompraDto
    {
        // Unidade da embalagem de compra do fornecedor (ex.: "CX"); o fator diz quantas unidades de estoque ela tem.
        [JsonPropertyName("unidade")]
        public string Unidade { get; init; } = string.Empty;

        [JsonPropertyName("fator")]
        public decimal Fator { get; init; } 
    }
}