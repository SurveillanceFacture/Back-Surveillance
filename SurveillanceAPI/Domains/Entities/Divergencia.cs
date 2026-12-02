using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Domains;

public class Divergencia
{
    public long DivergenciaId { get; private set; }
    public long ComparacaoId { get; private set; }
    public int NumeroItem {get; private set;}
    public string? CodigoProduto{get; private set;}
    public string? Ean {get; private set;}
    public string? CampoComparado { get; private set; } = null!;
    public string? ValorXml { get; private set; }
    public string? ValorJson { get; private set; }
    public GravidadeDivergencia Gravidade { get; private set; }
    public StatusDivergencia Status { get; private set; }
    public DateTime DataDeteccao { get; private set; }
    public Guid? ResolvidoPorUsuarioId { get; private set; }
    public DateTime? DataResolucao { get; private set; }
    public string? Observacao { get; private set; }
    public string? Cfop { get; private set; }
    public string? Transcricao { get; private set; }
    public bool TranscricaoGeradaPorIa { get; private set; }
    public string? MotivoSemCorrecao { get; private set; }
    public string? Tipo { get; private set; }
    public decimal? ImpactoFinanceiro { get; private set; }
    public decimal? ImpactoUnidades { get; private set; }
    public string? PorQueImporta { get; private set; }

    public Comparacao Comparacao { get; private set; } = null!;
    public Usuario? ResolvidoPorUsuario { get; private set; }

    private readonly List<HistoricoDivergencia> _historico = new();
    public IReadOnlyCollection<HistoricoDivergencia> Historico => _historico;

    private Divergencia() { }

    internal Divergencia(string campo, string? valorXml,
                          GravidadeDivergencia gravidade,string? motivoSemCorrecao = null,
                          string? tipo = null, decimal? impactoFinanceiro = null, decimal? impactoUnidades = null,
                          string? porQueImporta = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(campo);
        
        if (campo.Trim().Length > 200)
            throw new DomainException("Nome do campo muito longo.");

        if (!Enum.IsDefined(gravidade))
            throw new DomainException("Gravidade inválida.");

        
        Tipo = tipo is { Length: > 60 } ? tipo[..60] : tipo;
        ImpactoFinanceiro = impactoFinanceiro;
        ImpactoUnidades = impactoUnidades;
        PorQueImporta = porQueImporta is { Length: > 300 } ? porQueImporta[..300] : porQueImporta;      
        CampoComparado = campo.Trim();
        ValorXml = Truncar(valorXml);
        Gravidade = gravidade;
        Status = StatusDivergencia.Aberta;
        DataDeteccao = DateTime.UtcNow;
    }

    // Usado pela análise de documento: guarda também o item, o EAN e o valor do ERP.
    internal Divergencia(int numeroItem, string? codigoProduto, string? ean, string campo,
                         string? valorXml, string? valorErp, GravidadeDivergencia gravidade,
                         string? cfop = null,
                         string? transcricao = null, bool transcricaoGeradaPorIa = false,
                         string? motivoSemCorrecao = null)
        : this(campo, valorXml, gravidade)
    {
        Cfop = string.IsNullOrWhiteSpace(cfop) ? null : cfop.Trim();
        Transcricao = transcricao is { Length: > 4000 } ? transcricao[..4000] : transcricao;
        TranscricaoGeradaPorIa = transcricaoGeradaPorIa;
        MotivoSemCorrecao = string.IsNullOrWhiteSpace(motivoSemCorrecao) ? null : motivoSemCorrecao.Trim();
        NumeroItem = numeroItem;
        CodigoProduto = codigoProduto?.Trim();
        Ean = ean?.Trim();
        ValorJson = Truncar(valorErp);
    }

    public void IniciarAnalise(Guid usuarioId)
    {
        if (Status != StatusDivergencia.Aberta)
            throw new DomainException("Só divergências abertas podem entrar em análise.");

        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        RegistrarMudanca(StatusDivergencia.EmAnalise, usuarioId, null);
    }
    
    public void MarcarCorrecaoGerada(Guid usuarioId, string? observacao = null)
    {
        if (Status is not (StatusDivergencia.Aberta or StatusDivergencia.EmAnalise))
            throw new DomainException("Só divergências abertas ou em análise podem ter correção gerada.");
        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        RegistrarMudanca(StatusDivergencia.CorrecaoGerada, usuarioId, observacao);
    }

    public void Reabrir(Guid usuarioId, string? observacao = null)
    {
        if (Status != StatusDivergencia.CorrecaoGerada)
            throw new DomainException("Só divergências com correção gerada podem ser reabertas.");
        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        RegistrarMudanca(StatusDivergencia.Aberta, usuarioId, observacao);
    }

    public void Resolver(Guid usuarioId, string? observacao = null) =>
        Fechar(StatusDivergencia.Resolvida, usuarioId, observacao);

    public void Justificar(Guid usuarioId, string observacao)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(observacao);
        Fechar(StatusDivergencia.Justificada, usuarioId, observacao);
    }

    private void Fechar(StatusDivergencia novoStatus, Guid usuarioId, string? observacao)
    {
        if (Status is StatusDivergencia.Resolvida or StatusDivergencia.Justificada)
            throw new DomainException("Divergência já foi encerrada.");

        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        if (observacao is { Length: > 1000 })
            throw new DomainException("Observação muito longa.");

        ResolvidoPorUsuarioId = usuarioId;
        DataResolucao = DateTime.UtcNow;
        Observacao = observacao?.Trim();
        RegistrarMudanca(novoStatus, usuarioId, observacao);
    }

    private void RegistrarMudanca(StatusDivergencia novo, Guid usuarioId, string? observacao)
    {
        _historico.Add(new HistoricoDivergencia( Status, novo, usuarioId, observacao));
        Status = novo;
    }

    private static string? Truncar(string? valor) =>
        valor is null ? null : (valor.Length > 500 ? valor[..500] : valor);
}
