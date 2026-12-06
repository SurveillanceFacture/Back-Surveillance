using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Dto.DashboardDto;

// Filtro de período do seletor "Últimos 30 dias | Trimestre | Semestre".
public enum PeriodoDashboard
{
    Ultimos30Dias = 1,
    Trimestre = 2,
    Semestre = 3
}

public class FiltroDashboardDto
    {
        [EnumDataType(typeof(PeriodoDashboard))]
        public PeriodoDashboard Periodo { get; init; } = PeriodoDashboard.Ultimos30Dias;

    public Guid? LojaId { get; init; }

    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Use o formato AAAA-MM.")]
    public string? De { get; init; }

    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Use o formato AAAA-MM.")]
    public string? Ate { get; init; }
}

public class GravidadeContagemDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public GravidadeDivergencia Gravidade { get; init; }
    public int Total { get; init; }
}

public class DashboardResumoDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PeriodoDashboard Periodo { get; init; }

    public DateTime Inicio { get; init; }
    public DateTime Fim { get; init; }

    // Cartão "Notas Mensais": notas analisadas no período e variação sobre o período anterior.
    public int NotasAnalisadas { get; init; }
    public decimal? VariacaoNotasPercentual { get; init; }   // null quando o período anterior não tem notas

    // Cartão "Notas Validadas": sem divergência, ou com todas resolvidas/justificadas.
    public int NotasValidadas { get; init; }
    public decimal PercentualValidadas { get; init; }
    public int NotasComDivergencias { get; init; }

    // Cartão "Divergências".
    public int TotalDivergencias { get; init; }
    public int DivergenciasAbertas { get; init; }
    public IReadOnlyList<GravidadeContagemDto> PorGravidade { get; init; } = [];

    // Meta de notas lançadas no período = soma das metas mensais das lojas × meses do período.
    // null quando nenhuma loja do escopo tem meta cadastrada.
    public int? MetaNotas { get; init; }
    public decimal? PercentualMeta { get; init; }   // NotasAnalisadas / MetaNotas
}

public class EvolucaoMesDto
{
    public string Mes { get; init; } = string.Empty;          // "2026-11"
    public int NotasAnalisadas { get; init; }
    public int NotasValidadas { get; init; }
    public int Divergencias { get; init; }
    public int? Meta { get; init; }                           // meta mensal de notas (soma das lojas do escopo)
}

public class DashboardEvolucaoDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PeriodoDashboard Periodo { get; init; }

    public IReadOnlyList<EvolucaoMesDto> Meses { get; init; } = [];
}
