using System.Text.Json.Serialization;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.CorrecaoDto;

namespace SurveillanceAPI.Dto.ComparacaoDto;

public enum RiscoFiscal
{
    Nenhum = 0,
    Baixo = 1,
    Medio = 2,
    Alto = 3
}

public enum SituacaoCorrecao
{
    Disponivel = 1,            // há proposta válida: o botão "Aplicar correção automática" pode ser habilitado
    Aplicada = 2,              // a correção já foi aplicada; falta confirmar no ERP reenviado
    Expirada = 3,              // a proposta venceu: é preciso chamar POST /api/correcoes/propor de novo
    SemCorrecaoAutomatica = 4, // corrigir manualmente; o motivo vem em MotivoSemCorrecao
    Encerrada = 5              // divergência já resolvida ou justificada
}

public class CorrecaoDiagnosticoDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public SituacaoCorrecao Situacao { get; init; }

    public Guid? PropostaId { get; init; }
    public DateTime? ExpiraEm { get; init; }
    public IReadOnlyList<AlteracaoDto> Alteracoes { get; init; } = [];
    public string? MotivoSemCorrecao { get; init; }
}

public class ItemDiagnosticoDto
{
    public long DivergenciaId { get; init; }
    public string Codigo => $"APT-{DivergenciaId:D5}";
    public string Titulo { get; init; } = string.Empty;
    public string? Campo { get; init; }
    public int NumeroItem { get; init; }
    public string? Ean { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public GravidadeDivergencia Gravidade { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public StatusDivergencia Status { get; init; }

    public string? ValorXml { get; init; }
    public string? ValorErp { get; init; }

    public string? Transcricao { get; init; }
    public bool TranscricaoGeradaPorIa { get; init; }

    public string? Tipo { get; init; }
    public decimal? ImpactoFinanceiro { get; init; }
    public decimal? ImpactoUnidades { get; init; }
    public string? PorQueImporta { get; init; }

    public CorrecaoDiagnosticoDto Correcao { get; init; } = new();
}

public class DiagnosticoDto
{
    public long ComparacaoId { get; init; }
    public Guid LojaId { get; init; }
    public string LojaRazaoSocial { get; init; } = string.Empty;

    public string ChaveAcesso { get; init; } = string.Empty;
    public int NumeroNota { get; init; }
    public int Serie { get; init; }
    public string? CnpjEmitente { get; init; }
    public string? NomeEmitente { get; init; }
    public DateTime DataComparacao { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public StatusComparacao StatusComparacao { get; init; }

    public string? Resumo { get; init; }
    public bool ResumoGeradoPorIa { get; init; }

    public int TotalApontamentos { get; init; }
    public int TotalAbertos { get; init; }
    public int TotalCorrigiveis { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RiscoFiscal RiscoFiscal { get; init; }

    public IReadOnlyList<ItemDiagnosticoDto> Itens { get; init; } = [];
}
