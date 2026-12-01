namespace SurveillanceAPI.Dto.CatalogoDto;

public class ResumoCatalogoDto
{
    public int TotalProdutos { get; init; }

    // Produtos sem EAN nunca casam com itens de nota.
    public int SemEan { get; init; }

    // EANs que aparecem em mais de um produto: ficam ambíguos e não são usados no casamento.
    public int EansRepetidos { get; init; }

    public DateTime? AtualizadoEm { get; init; }
}