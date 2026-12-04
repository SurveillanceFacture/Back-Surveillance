using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP
{
    public class DocumentoMovimentacaoDto
    {
        [JsonPropertyName("chave")]
        public string Chave { get; init; } = string.Empty;

        // O ERP real manda o modelo como texto ("65"); aceita número e texto.
        [JsonPropertyName("modelo")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int Modelo { get; init; }

        [JsonPropertyName("serie")]
        public int Serie { get; init; }

        [JsonPropertyName("numero")]
        public int Numero { get; init; }

        [JsonPropertyName("data_emissao")]
        public DateOnly DataEmissao { get; init; }
    }
}