namespace SurveillanceAPI.Domains;

// Produto pertencente ao catálogo de uma loja específica.
public class CatalogoProduto
{
    public Guid CatalogoProdutoId { get; private set; }
    public Guid LojaId { get; private set; }
    public string Codigo { get; private set; } = null!;
    public string Ean { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public string Ncm { get; private set; } = string.Empty;
    public decimal PrecoVenda { get; private set; }
    public decimal CustoReferencia { get; private set; }
    public string Categoria { get; private set; } = string.Empty;
    public string UnidadeEstoque { get; private set; } = null!;
    public string UnidadeCompra { get; private set; } = string.Empty;
    public decimal Fator { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private CatalogoProduto() { }

    public CatalogoProduto(Guid lojaId, string codigo, string ean, string descricao, string ncm,
        string unidadeEstoque, string unidadeCompra, decimal fator, DateTime atualizadoEm,
        decimal custoReferencia = 0m, decimal precoVenda = 0m, string categoria = "")
    {
        if (lojaId == Guid.Empty) throw new ArgumentException("Loja inválida.", nameof(lojaId));
        CatalogoProdutoId = Guid.NewGuid();
        LojaId = lojaId; Codigo = codigo; Ean = ean; Descricao = descricao; Ncm = ncm;
        UnidadeEstoque = unidadeEstoque; UnidadeCompra = unidadeCompra; Fator = fator;
        AtualizadoEm = atualizadoEm; CustoReferencia = custoReferencia; PrecoVenda = precoVenda; Categoria = categoria;
    }
}