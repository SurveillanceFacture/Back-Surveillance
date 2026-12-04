using SurveillanceAPI.Core.Engine;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.Conciliacao;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Service;

public class ConciliacaoService
{
    private readonly ConciliacaoEngine _engine;
    private readonly IConciliacaoRepository _repository;

    public ConciliacaoService(ConciliacaoEngine engine, IConciliacaoRepository repository)
    {
        _engine = engine;
        _repository = repository;
    }

    public async Task<List<DivergenciasDto>> ConciliarEPersistirAsync(
        long comparacaoId,
        ConciliacaoRequestDto request,
        int limite,
        CancellationToken ct)
    {
        var comparacao = await _repository.ObterComparacaoComDivergenciasAsync(comparacaoId, ct)
            ?? throw new DomainException($"Comparação {comparacaoId} não encontrada.");

        var divergenciasDto = _engine.Conciliar(comparacaoId, request.ItensXml, request.ItensErp);

        foreach (var dto in divergenciasDto)
        {
            var gravidade = Enum.TryParse<GravidadeDivergencia>(dto.Gravidade, ignoreCase: true, out var parsed)
                ? parsed
                : GravidadeDivergencia.Media;

            comparacao.AdicionarDivergencia(
                tipoDivergencia: dto.TipoDivergencia,
                campo: dto.CampoComparado ?? "Geral",
                valorXml: dto.ValorXML,
                valorErp: dto.ValorERP,
                impactoFinanceiro: dto.ImpactoFinanceiro,
                gravidade: gravidade,
                numeroItem: dto.NumeroItem,
                codigoProduto: dto.CodigoProduto,
                ean: dto.Ean);

            var divergenciaCriada = comparacao.Divergencias.Last();
            divergenciaCriada.RegistrarDiagnostico(dto.Descricao, dto.AcaoRecomendada);
        }

        await _repository.SalvarAsync(ct);

        return divergenciasDto
            .OrderByDescending(d => d.ImpactoFinanceiro)
            .Take(limite)
            .ToList();
    }

    public async Task<IReadOnlyList<DivergenciasDto>> ListarDivergenciasAsync(
        long comparacaoId,
        CancellationToken ct)
    {
        var divergencias = await _repository.ListarDivergenciasPorComparacaoAsync(comparacaoId, ct);

        return divergencias.Select(d => new DivergenciasDto
        {
            ComparacaoId = d.ComparacaoId,
            NumeroItem = d.NumeroItem,
            CodigoProduto = d.CodigoProduto,
            Ean = d.Ean,
            TipoDivergencia = d.TipoDivergencia,
            CampoComparado = d.CampoComparado ?? string.Empty,
            ValorXML = d.ValorXml,
            ValorERP = d.ValorJson,
            ImpactoFinanceiro = d.ImpactoFinanceiro??0m,
            Gravidade = d.Gravidade.ToString(),
            Descricao = d.Descricao!,
            AcaoRecomendada = d.AcaoRecomendada!
        }).ToList();
    }
}