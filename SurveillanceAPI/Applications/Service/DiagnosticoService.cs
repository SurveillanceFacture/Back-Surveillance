using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Dto.ComparacaoDto;
using SurveillanceAPI.Dto.CorrecaoDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Service;

// Reconstrói a tela "Diagnósticos da IA" a partir do que foi gravado em POST /api/correcoes/propor,
// sem precisar reenviar a nota nem o JSON do ERP.
public class DiagnosticoService
{
    private readonly AppDbContext _db;

    public DiagnosticoService(AppDbContext db) => _db = db;

    public async Task<DiagnosticoDto> ObterAsync(long comparacaoId, Guid usuarioId, CancellationToken ct)
    {
        // Fora do escopo do auditor = "não encontrada".
        var comparacao = await _db.Comparacoes
            .AsNoTracking()
            .Include(c => c.Loja)
            .Include(c => c.Divergencias)
            .FirstOrDefaultAsync(c => c.ComparacaoId == comparacaoId && c.Loja.AuditorUsuarioId == usuarioId, ct)
            ?? throw new DomainException.NaoEncontradoException("Análise não encontrada.");

        var propostas = (await _db.CorrecoesErp
                .AsNoTracking()
                .Where(p => p.ComparacaoId == comparacaoId)
                .ToListAsync(ct))
            .Select(p => (Proposta: p, Alteracoes: p.Alteracoes()))
            .ToList();

        var agora = DateTime.UtcNow;

        var itens = comparacao.Divergencias
            .OrderByDescending(d => (int)d.Gravidade)
            .ThenBy(d => d.NumeroItem)
            .ThenBy(d => d.DivergenciaId)
            .Select(d => Montar(d, propostas, agora))
            .ToList();

        var abertas = comparacao.Divergencias.Where(Aberta).ToList();

        return new DiagnosticoDto
        {
            ComparacaoId = comparacao.ComparacaoId,
            LojaId = comparacao.LojaId,
            LojaRazaoSocial = comparacao.Loja.RazaoSocial,
            ChaveAcesso = comparacao.ChaveDocumento,
            NumeroNota = comparacao.NumeroNota,
            Serie = comparacao.Serie,
            CnpjEmitente = comparacao.CnpjEmitente,
            NomeEmitente = comparacao.NomeEmitente,
            DataComparacao = comparacao.DataComparacao,
            StatusComparacao = comparacao.Status,
            Resumo = comparacao.Resumo,
            ResumoGeradoPorIa = comparacao.ResumoGeradoPorIa,
            TotalApontamentos = itens.Count,
            TotalAbertos = abertas.Count,
            TotalCorrigiveis = itens.Count(i => i.Correcao.Situacao == SituacaoCorrecao.Disponivel),
            RiscoFiscal = CalcularRisco(abertas),
            Itens = itens
        };
    }

    private static ItemDiagnosticoDto Montar(
        Divergencia d,
        List<(CorrecaoErp Proposta, IReadOnlyList<AlteracaoErp> Alteracoes)> propostas,
        DateTime agora)
    {
        // Mesmo critério de CorrecaoService.AplicarAsync: EAN do item + campo comparado alterado (não derivado).
        var par = propostas.FirstOrDefault(x =>
            (x.Proposta.Ean ?? string.Empty) == (d.Ean ?? string.Empty)
            && x.Alteracoes.Any(a => !a.Derivada && a.CampoComparado == d.CampoComparado));

        return new ItemDiagnosticoDto
        {
            DivergenciaId = d.DivergenciaId,
            Titulo = Titulo(d),
            Campo = d.CampoComparado,
            NumeroItem = d.NumeroItem??0,
            Ean = d.Ean,
            Gravidade = d.Gravidade,
            Status = d.Status,
            ValorXml = d.ValorXml,
            ValorErp = d.ValorJson,
            Transcricao = d.Transcricao,
            TranscricaoGeradaPorIa = d.TranscricaoGeradaPorIa,
            Tipo = d.Tipo,
            ImpactoFinanceiro = d.ImpactoFinanceiro,
            ImpactoUnidades = d.ImpactoUnidades,
            PorQueImporta = d.PorQueImporta,
            Correcao = MontarCorrecao(d, par.Proposta, par.Alteracoes, agora)
        };
    }

    private static CorrecaoDiagnosticoDto MontarCorrecao(
        Divergencia d, CorrecaoErp? proposta, IReadOnlyList<AlteracaoErp>? alteracoes, DateTime agora)
    {
        if (d.Status is StatusDivergencia.Resolvida or StatusDivergencia.Justificada)
            return new CorrecaoDiagnosticoDto { Situacao = SituacaoCorrecao.Encerrada };

        if (proposta is null)
            return new CorrecaoDiagnosticoDto
            {
                Situacao = SituacaoCorrecao.SemCorrecaoAutomatica,
                MotivoSemCorrecao = d.MotivoSemCorrecao
            };

        var situacao =
            proposta.Status == StatusCorrecaoErp.Aplicada ? SituacaoCorrecao.Aplicada
            : agora > proposta.ExpiraEm ? SituacaoCorrecao.Expirada
            : SituacaoCorrecao.Disponivel;

        return new CorrecaoDiagnosticoDto
        {
            Situacao = situacao,
            PropostaId = proposta.CorrecaoErpId,
            ExpiraEm = proposta.ExpiraEm,
            Alteracoes = (alteracoes ?? [])
                .Select(a => new AlteracaoDto
                {
                    Campo = a.Campo,
                    Antes = a.Antes,
                    Depois = a.Depois,
                    Derivada = a.Derivada
                })
                .ToList()
        };
    }

    private static bool Aberta(Divergencia d) =>
        d.Status is not (StatusDivergencia.Resolvida or StatusDivergencia.Justificada);

    // Risco pelo pior caso ainda em aberto: Crítica = Alto, Alta = Médio, Média/Baixa = Baixo.
    private static RiscoFiscal CalcularRisco(IReadOnlyCollection<Divergencia> abertas)
    {
        if (abertas.Count == 0) return RiscoFiscal.Nenhum;
        if (abertas.Any(d => d.Gravidade == GravidadeDivergencia.Critica)) return RiscoFiscal.Alto;
        if (abertas.Any(d => d.Gravidade == GravidadeDivergencia.Alta)) return RiscoFiscal.Medio;
        return RiscoFiscal.Baixo;
    }

    private static string Titulo(Divergencia d) => d.CampoComparado switch
    {
        "NCM" => $"Divergência de NCM (item {d.NumeroItem})",
        "Quantidade" => $"Divergência de quantidade (item {d.NumeroItem})",
        "ValorUnitario" => $"Divergência de valor unitário (item {d.NumeroItem})",
        "ItemNoErp" => $"Item (EAN {d.Ean}) lançado no ERP e ausente na nota",
        "NumeroItem" => $"Item {d.NumeroItem} não lançado no ERP",
        var outro => $"Divergência em {outro} (item {d.NumeroItem})"
    };
}
