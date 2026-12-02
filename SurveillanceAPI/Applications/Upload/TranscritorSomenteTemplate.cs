using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Upload;

public sealed class TranscritorSomenteTemplate : ITranscritorDivergencias
{
    public Task<ResultadoTranscricao> TranscreverAsync(AnaliseDocumento analise, CancellationToken ct = default)
    {
        var fatos = FatoDivergenciaFactory.Criar(analise);

        var itens = fatos
            .Select(f => new TextoItem(TranscricaoTemplate.Item(f), false))
            .ToList();

        var resumo = TranscricaoTemplate.Resumo(ResumoDados.De(fatos));

        return Task.FromResult(new ResultadoTranscricao(itens, resumo, false));
    }
}