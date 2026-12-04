namespace SurveillanceAPI.Domains;

public class EventoFiscalRegistro
{
    public const string Cancelamento = "110111";

    public Guid EventoFiscalRegistroId { get; private set; }
    public Guid AuditorUsuarioId { get; private set; }
    public string Chave { get; private set; } = null!;
    public string TipoEvento { get; private set; } = null!;
    public DateTime DataEvento { get; private set; }
    public string? Protocolo { get; private set; }
    public string? CStat { get; private set; }
    public DateTime EnviadoEm { get; private set; }

    private EventoFiscalRegistro() { }

    public EventoFiscalRegistro(Guid auditorUsuarioId, string chave, string tipoEvento, DateTime dataEvento,
        string? protocolo, string? cStat, DateTime enviadoEm)
    {
        EventoFiscalRegistroId = Guid.NewGuid();
        AuditorUsuarioId = auditorUsuarioId;
        Chave = chave;
        TipoEvento = tipoEvento;
        DataEvento = dataEvento;
        Protocolo = protocolo is { Length: > 30 } ? protocolo[..30] : protocolo;
        CStat = cStat is { Length: > 5 } ? cStat[..5] : cStat;
        EnviadoEm = enviadoEm;
    }
}