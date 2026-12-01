using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP
{
    public class MovimentacaoErpDto
    {
        // O ERP real manda só o código ("L01"); o formato antigo era um objeto. O conversor aceita os dois.
        [JsonPropertyName("loja")]
        [JsonConverter(typeof(LojaErpJsonConverter))]
        public LojaDto Loja { get; init; } = new();

        [JsonPropertyName("competencia")]
        // O ERP real manda "2026-07" (mês, sem dia), que DateOnly não lê.
        public string Competencia { get; init; } = string.Empty;

        [JsonPropertyName("sistema")]
        public string Sistema { get; init; } = string.Empty;

        [JsonPropertyName("gerado_em")]
        public DateTime Gerado_em { get; init; }

        [JsonPropertyName("total_movimentacoes")]
        public int TotalMovimentacoes { get; init; }

        [JsonPropertyName("movimentacoes")]
        public List<LancamentoMovimentacaoDto> Movimentacoes { get; init; } = new();

    }
}