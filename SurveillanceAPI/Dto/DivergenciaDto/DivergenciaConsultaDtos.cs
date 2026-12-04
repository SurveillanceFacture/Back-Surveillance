using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Dto.DivergenciaDto;

public class FiltroDivergenciaDto
{
    [Range(1, int.MaxValue)]
    public int Pagina { get; init; } = 1;

    [Range(1, 100)]
    public int Tamanho { get; init; } = 20;

    // Chave de acesso (total ou parcial), número da nota ou CNPJ do emitente.
    [StringLength(60)]
    public string? Busca { get; init; }

    public GravidadeDivergencia? Gravidade { get; init; }
    public StatusDivergencia? Status { get; init; }
    public Guid? LojaId { get; init; }

    // "Mais filtros"
    public DateTime? DataInicio { get; init; }
    public DateTime? DataFim { get; init; }
}

public class DivergenciaListaItemDto
{
    public long DivergenciaId { get; init; }
    public string Codigo => $"APT-{DivergenciaId:D5}";
    public long ComparacaoId { get; init; }
    public Guid LojaId { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public GravidadeDivergencia Gravidade { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public StatusDivergencia Status { get; init; }

    public string? Campo { get; init; }
    public int NumeroItem { get; init; }
    public string? Ean { get; init; }

    public int NumeroNota { get; init; }
    public string? CnpjEmitente { get; init; }
    public string? NomeEmitente { get; init; }
    public string ChaveAcesso { get; init; } = string.Empty;
    public string? Cfop { get; init; }
    public DateTime DataDeteccao { get; init; }
    public string? Tipo { get; init; }
    public decimal? ImpactoFinanceiro { get; init; }
    public decimal? ImpactoUnidades { get; init; }
    public string? PorQueImporta { get; init; }
}

public class HistoricoDivergenciaDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public StatusDivergencia StatusAnterior { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public StatusDivergencia StatusNovo { get; init; }

    public string Usuario { get; init; } = string.Empty;
    public string? Observacao { get; init; }
    public DateTime DataAlteracao { get; init; }
}

public class DivergenciaDetalheDto : DivergenciaListaItemDto
{
    public string LojaRazaoSocial { get; init; } = string.Empty;
    public int Serie { get; init; }
    public decimal ValorTotalNota { get; init; }
    public string? CodigoProduto { get; init; }

    public string? ValorXml { get; init; }
    public string? ValorErp { get; init; }

    // Preenchida só quando os dois valores são numéricos (ex.: valor unitário, quantidade).
    public decimal? Diferenca { get; set; }

    public string? Transcricao { get; init; }
    public bool TranscricaoGeradaPorIa { get; init; }
    public string? Observacao { get; init; }
    public DateTime? DataResolucao { get; init; }

    public IReadOnlyList<HistoricoDivergenciaDto> Historico { get; init; } = [];
}
