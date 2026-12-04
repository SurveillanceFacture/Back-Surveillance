namespace SurveillanceAPI.Domains;

public class ErpMes
{
    public Guid ErpMesId { get; private set; }
    public Guid LojaId { get; private set; }
    public string Competencia { get; private set; } = null!;   // yyyy-MM
    public string Conteudo { get; private set; } = null!;
    public string HashSha256 { get; private set; } = null!;
    public int TotalLancamentos { get; private set; }
    public Guid EnviadoPorUsuarioId { get; private set; }
    public DateTime EnviadoEm { get; private set; }

    private ErpMes() { }

    public ErpMes(Guid lojaId, string competencia, string conteudo, string hash, int totalLancamentos,
        Guid usuarioId, DateTime agora)
    {
        ErpMesId = Guid.NewGuid();
        LojaId = lojaId;
        Competencia = competencia;
        Substituir(conteudo, hash, totalLancamentos, usuarioId, agora);
    }

    public void Substituir(string conteudo, string hash, int totalLancamentos, Guid usuarioId, DateTime agora)
    {
        Conteudo = conteudo;
        HashSha256 = hash;
        TotalLancamentos = totalLancamentos;
        EnviadoPorUsuarioId = usuarioId;
        EnviadoEm = agora;
    }
}