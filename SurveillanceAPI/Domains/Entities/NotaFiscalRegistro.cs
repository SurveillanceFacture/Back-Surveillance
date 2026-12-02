namespace SurveillanceAPI.Domains;

public class NotaFiscalRegistro
{
    public Guid NotaFiscalRegistroId { get; private set; }
    public Guid LojaId { get; private set; }
    public Guid AuditorUsuarioId { get; private set; }
    public string Chave { get; private set; } = null!;
    public int Modelo { get; private set; }
    public TipoNotaFiscal Tipo { get; private set; }
    public int NumeroNota { get; private set; }
    public int Serie { get; private set; }

    // Horário de parede do XML (sem converter fuso) e o mês dele: o fechamento é por mês de emissão local.
    public DateTime DataEmissao { get; private set; }
    public string Competencia { get; private set; } = null!;   // yyyy-MM

    public string CnpjEmitente { get; private set; } = null!;
    public string? NomeEmitente { get; private set; }
    public string? CnpjDestinatario { get; private set; }
    public decimal ValorTotal { get; private set; }
    public string? StatusProtocolo { get; private set; }
    public bool NaoAutorizada { get; private set; }
    public bool ChaveInvalida { get; private set; }
    public string HashXml { get; private set; } = null!;

    // Quantas vezes este XML veio no último envio (cópias do mesmo arquivo).
    public int Copias { get; private set; }
    public DateTime EnviadoEm { get; private set; }

    private readonly List<NotaFiscalItemRegistro> _itens = new();
    public IReadOnlyCollection<NotaFiscalItemRegistro> Itens => _itens;

    private NotaFiscalRegistro() { }

    public NotaFiscalRegistro(
        Guid lojaId, Guid auditorUsuarioId, string chave, int modelo, TipoNotaFiscal tipo,
        int numeroNota, int serie, DateTime dataEmissao, string competencia,
        string cnpjEmitente, string? nomeEmitente, string? cnpjDestinatario, decimal valorTotal,
        string? statusProtocolo, bool naoAutorizada, bool chaveInvalida,
        string hashXml, int copias, DateTime enviadoEm)
    {
        NotaFiscalRegistroId = Guid.NewGuid();
        LojaId = lojaId;
        AuditorUsuarioId = auditorUsuarioId;
        Chave = chave;
        Preencher(modelo, tipo, numeroNota, serie, dataEmissao, competencia, cnpjEmitente, nomeEmitente,
            cnpjDestinatario, valorTotal, statusProtocolo, naoAutorizada, chaveInvalida, hashXml, copias, enviadoEm);
    }

    public void AdicionarItem(NotaFiscalItemRegistro item) => _itens.Add(item);

    // Reenvio da mesma nota: copia os dados da versão nova e troca os itens.
    // Quem chama remove os itens antigos do contexto antes (RemoveRange).
    public void SubstituirPor(NotaFiscalRegistro nova)
    {
        Preencher(nova.Modelo, nova.Tipo, nova.NumeroNota, nova.Serie, nova.DataEmissao, nova.Competencia,
            nova.CnpjEmitente, nova.NomeEmitente, nova.CnpjDestinatario, nova.ValorTotal, nova.StatusProtocolo,
            nova.NaoAutorizada, nova.ChaveInvalida, nova.HashXml, nova.Copias, nova.EnviadoEm);

        _itens.Clear();
        _itens.AddRange(nova._itens);
    }

    private void Preencher(
        int modelo, TipoNotaFiscal tipo, int numeroNota, int serie, DateTime dataEmissao, string competencia,
        string cnpjEmitente, string? nomeEmitente, string? cnpjDestinatario, decimal valorTotal,
        string? statusProtocolo, bool naoAutorizada, bool chaveInvalida, string hashXml, int copias,
        DateTime enviadoEm)
    {
        Modelo = modelo;
        Tipo = tipo;
        NumeroNota = numeroNota;
        Serie = serie;
        DataEmissao = dataEmissao;
        Competencia = competencia;
        CnpjEmitente = Cortar(cnpjEmitente, 14)!;
        NomeEmitente = Cortar(nomeEmitente, 150);
        CnpjDestinatario = Cortar(cnpjDestinatario, 14);
        ValorTotal = valorTotal;
        StatusProtocolo = Cortar(statusProtocolo, 5);
        NaoAutorizada = naoAutorizada;
        ChaveInvalida = chaveInvalida;
        HashXml = hashXml;
        Copias = copias < 1 ? 1 : copias;
        EnviadoEm = enviadoEm;
    }

    internal static string? Cortar(string? texto, int max)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var t = texto.Trim();
        return t.Length > max ? t[..max] : t;
    }
}