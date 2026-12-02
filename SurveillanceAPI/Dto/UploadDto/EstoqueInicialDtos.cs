namespace SurveillanceAPI.Dto.UploadDto;

public sealed class EstoqueInicialLojaResumoDto
{
    public Guid LojaId { get; init; }
    public string Loja { get; init; } = string.Empty;
    public int TotalItens { get; init; }
    public decimal TotalUnidades { get; init; }
    public int ProdutosNaoCatalogados { get; init; }
    public int UnidadesDivergentes { get; init; }
    public bool SubstituiuSnapshotAnterior { get; init; }
}

public sealed class EstoqueInicialResumoDto
{
    public DateOnly DataReferencia { get; init; }
    public string Unidade { get; init; } = string.Empty;
    public int TotalLojas { get; init; }
    public int TotalItens { get; init; }
    public decimal TotalUnidades { get; init; }
    public bool ResumoDeUpload { get; init; }
    public DateTime? EnviadoEm { get; init; }
    public IReadOnlyList<EstoqueInicialLojaResumoDto> Lojas { get; init; } = Array.Empty<EstoqueInicialLojaResumoDto>();
}