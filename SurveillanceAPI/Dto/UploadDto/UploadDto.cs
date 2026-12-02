namespace SurveillanceAPI.Dto.UploadDto;

public class ErpMesResumoDto
{
    public Guid LojaId { get; init; }
    public string LojaRazaoSocial { get; init; } = string.Empty;
    public string Competencia { get; init; } = string.Empty;
    public int TotalLancamentos { get; init; }
    public int? Entradas { get; init; }
    public int? Saidas { get; init; }

    public int? IdsRepetidos { get; init; }
    public bool SubstituiuArquivoAnterior { get; init; }
    public DateTime EnviadoEm { get; init; }
}

public class DivergenciaUploadDto
{
    public int? NumeroItem { get; init; }
    public string? Ean { get; init; }
    public string Campo { get; init; } = string.Empty;
    public string Gravidade { get; init; } = string.Empty;
    public string Transcricao { get; init; } = string.Empty;
    public string? MotivoSemCorrecao { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public decimal? ImpactoFinanceiro { get; init; }
    public decimal? ImpactoUnidades { get; init; }
    public string PorQueImporta { get; init; } = string.Empty;
}

public class ArquivoResultadoDto
{
    public string Arquivo { get; init; } = string.Empty;

    public string Situacao { get; init; } = string.Empty;

    public string? Motivo { get; init; }

    public long? ComparacaoId { get; init; }
    public string? ChaveAcesso { get; init; }
    public int? NumeroNota { get; init; }
    public string? LojaRazaoSocial { get; init; }
    public string? Resumo { get; init; }
    public int TotalDivergencias { get; init; }
    public List<DivergenciaUploadDto> Divergencias { get; init; } = new();
    public ArquivoResultadoDto SemDetalhes() => new()
    {
        Arquivo = Arquivo, Situacao = Situacao, Motivo = Motivo, ComparacaoId = ComparacaoId,
        ChaveAcesso = ChaveAcesso, NumeroNota = NumeroNota, LojaRazaoSocial = LojaRazaoSocial,
        Resumo = Resumo, TotalDivergencias = TotalDivergencias
    };
}

public class ResultadoUploadDto
{
    public int TotalArquivos { get; init; }
    public int Conformes { get; init; }
    public int ComDivergencias { get; init; }
    public int Recusados { get; init; }
    public int Duplicados { get; init; }
    public int JaAnalisadas { get; init; }
    public int EventosRegistrados { get; init; }
    public int Ignorados { get; init; }
    public bool Resumido { get; init; }
    public List<ArquivoResultadoDto> Arquivos { get; init; } = new();
}