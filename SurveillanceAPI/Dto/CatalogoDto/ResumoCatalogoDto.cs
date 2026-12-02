namespace SurveillanceAPI.Dto.CatalogoDto;

public class ResumoCatalogoDto
{
    public int TotalProdutos { get; init; }
    public int SemEan { get; init; }
    public int ProdutosSemCusto { get; init; }
    public int EansRepetidos { get; init; }
    public DateTime? AtualizadoEm { get; init; }
}