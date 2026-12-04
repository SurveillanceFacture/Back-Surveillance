namespace SurveillanceAPI.Domains;

public class NotaFiscalItemRegistro
{
    public long NotaFiscalItemRegistroId { get; private set; }
    public Guid NotaFiscalRegistroId { get; private set; }
    public int NumeroItem { get; private set; }
    public string Ean { get; private set; } = string.Empty;
    public string CodigoProdutoXml { get; private set; } = string.Empty;

    public string? CodigoProduto { get; private set; }
    public string Cfop { get; private set; } = string.Empty;
    public string Ncm { get; private set; } = string.Empty;
    public string Unidade { get; private set; } = string.Empty;
    public decimal Quantidade { get; private set; }
    public decimal ValorUnitario { get; private set; }
    public decimal ValorTotal { get; private set; }

    public decimal? QuantidadeEstoque { get; private set; }

    private NotaFiscalItemRegistro() { }

    public NotaFiscalItemRegistro(
        int numeroItem, string? ean, string? codigoProdutoXml, string? codigoProduto, string? cfop, string? ncm,
        string? unidade, decimal quantidade, decimal valorUnitario, decimal valorTotal, decimal? quantidadeEstoque)
    {
        NumeroItem = numeroItem;
        Ean = NotaFiscalRegistro.Cortar(ean, 14) ?? string.Empty;
        CodigoProdutoXml = NotaFiscalRegistro.Cortar(codigoProdutoXml, 60) ?? string.Empty;
        CodigoProduto = NotaFiscalRegistro.Cortar(codigoProduto, 30);
        Cfop = NotaFiscalRegistro.Cortar(cfop, 4) ?? string.Empty;
        Ncm = NotaFiscalRegistro.Cortar(ncm, 8) ?? string.Empty;
        Unidade = NotaFiscalRegistro.Cortar(unidade, 6) ?? string.Empty;
        Quantidade = quantidade;
        ValorUnitario = valorUnitario;
        ValorTotal = valorTotal;
        QuantidadeEstoque = quantidadeEstoque;
    }
}