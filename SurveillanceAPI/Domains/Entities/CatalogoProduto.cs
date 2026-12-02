namespace SurveillanceAPI.Domains;

// Linha do catálogo de produtos de um auditor (produtos.json do ERP). Sobe inteiro e substitui o anterior.
// Existe porque o lançamento do ERP só traz codigo_produto e a nota só traz EAN: o catálogo liga os dois
// e diz quantas unidades de estoque tem a embalagem de compra (ex.: 1 CX = 6 UN).
public class CatalogoProduto
{
    public Guid CatalogoProdutoId { get; private set; }
    public Guid AuditorUsuarioId { get; private set; }
    public string Codigo { get; private set; } = null!;
    public string Ean { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public string Ncm { get; private set; } = string.Empty;
    public decimal CustoReferencia { get; private set; }
    public string UnidadeEstoque { get; private set; } = null!;
    public string UnidadeCompra { get; private set; } = string.Empty;
    public decimal Fator { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    private CatalogoProduto() { }

    public CatalogoProduto(
        Guid auditorUsuarioId, string codigo, string ean, string descricao, string ncm,
        string unidadeEstoque, string unidadeCompra, decimal fator, DateTime atualizadoEm, decimal custoReferencia = 0m)
    {
        CatalogoProdutoId = Guid.NewGuid();
        AuditorUsuarioId = auditorUsuarioId;
        Codigo = codigo;
        Ean = ean;
        Descricao = descricao;
        Ncm = ncm;
        UnidadeEstoque = unidadeEstoque;
        UnidadeCompra = unidadeCompra;
        Fator = fator;
        AtualizadoEm = atualizadoEm;
        CustoReferencia = custoReferencia;
    }
}