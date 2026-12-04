using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Domains;

public class Comparacao
{
    public long ComparacaoId { get; private set; }
    public Guid LojaId { get; private set; }
    public Guid AuditorUsuarioId { get; private set; }
    public string ChaveDocumento { get; private set; } = null!;
    public string HashXml { get; private set; } = null!;
    public StatusComparacao Status { get; private set; }
    public DateTime DataComparacao { get; private set; }

    // Dados da nota analisada (gravados em "propor" para listar/filtrar sem reenviar o XML).
    public int NumeroNota { get; private set; }
    public int Serie { get; private set; }
    public string? CnpjEmitente { get; private set; }
    public string? NomeEmitente { get; private set; }
    public decimal ValorTotalNota { get; private set; }
    public DateTime? DataEmissaoNota { get; private set; }
    public string? Resumo { get; private set; }
    public bool ResumoGeradoPorIa { get; private set; }

    public Loja Loja { get; private set; } = null!;
    public Usuario Auditor { get; private set; } = null!;

    private readonly List<Divergencia> _divergencias = new();
    public IReadOnlyCollection<Divergencia> Divergencias => _divergencias;

    private Comparacao() { }

    public Comparacao(Guid lojaId, Guid auditorUsuarioId, string chaveDocumento,
                      string hashXml, int numeroNota = 0, int serie = 0, string? cnpjEmitente = null,
                      decimal valorTotalNota = 0m, DateTimeOffset? dataEmissao = null,
                      string? resumo = null, bool resumoGeradoPorIa = false,
                      string? nomeEmitente = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chaveDocumento);

        if (lojaId == Guid.Empty)
            throw new DomainException("Loja inválida.");

        if (auditorUsuarioId == Guid.Empty)
            throw new DomainException("Auditor inválido.");

        if (chaveDocumento.Trim().Length > 44)
            throw new DomainException("Chave do documento inválida.");

        LojaId = lojaId;
        AuditorUsuarioId = auditorUsuarioId;
        ChaveDocumento = chaveDocumento.Trim();
        HashXml = hashXml;
        NumeroNota = numeroNota;
        Serie = serie;
        CnpjEmitente = string.IsNullOrWhiteSpace(cnpjEmitente) ? null : cnpjEmitente.Trim();
        var nome = nomeEmitente?.Trim();
        NomeEmitente = string.IsNullOrEmpty(nome) ? null : nome.Length > 150 ? nome[..150] : nome;
        ValorTotalNota = valorTotalNota;
        DataEmissaoNota = dataEmissao?.UtcDateTime;
        Resumo = resumo is { Length: > 4000 } ? resumo[..4000] : resumo;
        ResumoGeradoPorIa = resumoGeradoPorIa;
        Status = StatusComparacao.Conforme;
        DataComparacao = DateTime.UtcNow;
    }

    public decimal ImpactoFinanceiroTotal => _divergencias.Sum(d => d.ImpactoFinanceiro?? 0m);

    public void AdicionarDivergencia(
        string tipoDivergencia,
        string campo,
        string? valorXml,
        string? valorErp,
        decimal impactoFinanceiro,
        GravidadeDivergencia gravidade,
        int? numeroItem = null,
        string? codigoProduto = null,
        string? ean = null)
    {
        var divergencia = new Divergencia(
            ComparacaoId,
            tipoDivergencia,
            campo,
            valorXml,
            valorErp,
            impactoFinanceiro,
            gravidade,
            numeroItem,
            codigoProduto,
            ean);

        _divergencias.Add(divergencia);
        Status = StatusComparacao.ComDivergencias;
    }

    public void RecalcularStatus()
    {
        if (Divergencias.Count == 0)
        {
            Status = StatusComparacao.Conforme;
            return;
        }

        if (Divergencias.All(d => d.Status is StatusDivergencia.Resolvida or StatusDivergencia.Justificada))
        {
            Status = StatusComparacao.Regularizada;
            return;
        }

        Status = StatusComparacao.ComDivergencias;
    }




    public void AdicionarDivergencia(int numeroItem, string? codigoProduto, string? ean, string campo,
        string? valorXml, string? valorErp, GravidadeDivergencia gravidade,
        string? cfop = null, string? transcricao = null, bool transcricaoGeradaPorIa = false,
        string? motivoSemCorrecao = null,
        string? tipo = null, decimal? impactoFinanceiro = null, decimal? impactoUnidades = null,
        string? porQueImporta = null)
    {
        _divergencias.Add(new Divergencia(numeroItem, codigoProduto, ean, campo, valorXml, valorErp, gravidade,
            cfop, transcricao, transcricaoGeradaPorIa, motivoSemCorrecao,
            tipo, impactoFinanceiro, impactoUnidades, porQueImporta));
        Status = StatusComparacao.ComDivergencias;
    }
}