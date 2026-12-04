namespace SurveillanceAPI.Domains;

public class EstoqueInicialItem
{
    public Guid EstoqueInicialItemId { get; private set; }
    public Guid EstoqueInicialId { get; private set; }
    public string CodigoProduto { get; private set; } = null!;
    public decimal Quantidade { get; private set; }

    private EstoqueInicialItem() { }

    public EstoqueInicialItem(Guid estoqueInicialId, string codigoProduto, decimal quantidade)
    {
        EstoqueInicialItemId = Guid.NewGuid();
        EstoqueInicialId = estoqueInicialId;
        CodigoProduto = codigoProduto;
        Quantidade = quantidade;
    }
}