namespace SurveillanceAPI.Domains;

// Snapshot de estoque por loja e data de referência.
public class EstoqueInicial
{
    public Guid EstoqueInicialId { get; private set; }
    public Guid LojaId { get; private set; }
    public DateOnly DataReferencia { get; private set; }
    public string Unidade { get; private set; } = null!;
    public string HashSha256 { get; private set; } = null!;
    public int TotalItens { get; private set; }
    public Guid EnviadoPorUsuarioId { get; private set; }
    public DateTime EnviadoEm { get; private set; }

    private readonly List<EstoqueInicialItem> _itens = new();
    public IReadOnlyCollection<EstoqueInicialItem> Itens => _itens;

    private EstoqueInicial() { }

    public EstoqueInicial(Guid id, Guid lojaId, DateOnly dataReferencia, string unidade, string hash,
        Guid enviadoPor, DateTime enviadoEm, IEnumerable<EstoqueInicialItem> itens)
    {
        EstoqueInicialId = id;
        LojaId = lojaId;
        Substituir(dataReferencia, unidade, hash, enviadoPor, enviadoEm, itens);
    }

    public void Substituir(DateOnly dataReferencia, string unidade, string hash, Guid enviadoPor,
        DateTime enviadoEm, IEnumerable<EstoqueInicialItem> itens)
    {
        DataReferencia = dataReferencia;
        Unidade = unidade;
        HashSha256 = hash;
        EnviadoPorUsuarioId = enviadoPor;
        EnviadoEm = enviadoEm;
        _itens.Clear();
        _itens.AddRange(itens);
        TotalItens = _itens.Count;
    }
}