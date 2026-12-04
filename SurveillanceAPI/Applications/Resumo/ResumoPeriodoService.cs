using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SurveillanceAPI.Applications.Estoque;
using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Applications.Ranking;
using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Resumo;

public sealed record ResumoPeriodoDto(string Texto, bool GeradoPorIa, FatosResumo Dados);

// A IA só narra os totais que o motor entregou. Qualquer texto que fuja disso vira o template.
public sealed class ResumoPeriodoService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Dictionary<string, object> Schema = new()
    {
        ["type"] = "object",
        ["properties"] = new Dictionary<string, object>
        {
            ["resumo"] = new Dictionary<string, object> { ["type"] = "string" }
        },
        ["required"] = new[] { "resumo" },
        ["additionalProperties"] = false
    };

    private const string Prompt =
        "Você escreve o resumo executivo de uma auditoria fiscal para o dono de uma rede de lojas. " +
        "Receba os totais dentro de <dados> e escreva de 2 a 4 frases em português do Brasil. " +
        "Regras: use SOMENTE números que aparecem nos dados, copiados exatamente como estão escritos; " +
        "não calcule, não some, não arredonde, não use porcentagens; " +
        "não explique motivos, não levante hipóteses, não dê recomendações e não use as palavras causa, provavelmente ou recomendo; " +
        "apenas descreva o que os totais mostram. Responda somente com o JSON pedido.";

    private readonly FechamentoService _fechamento;
    private readonly EstoqueService _estoque;
    private readonly RankingService _ranking;
    private readonly IGroqChatClient _groq;
    private readonly GroqOptions _opt;
    private readonly ILogger<ResumoPeriodoService> _log;

    public ResumoPeriodoService(
        FechamentoService fechamento, EstoqueService estoque, RankingService ranking,
        IGroqChatClient groq, IOptions<GroqOptions> options, ILogger<ResumoPeriodoService> log)
    {
        _fechamento = fechamento;
        _estoque = estoque;
        _ranking = ranking;
        _groq = groq;
        _opt = options.Value;
        _log = log;
    }

    public async Task<ResumoPeriodoDto> GerarAsync(Guid auditorId, string? inicio, string? fim, CancellationToken ct)
    {
        // Sequencial de propósito: os três serviços compartilham o mesmo DbContext (não é thread-safe).
        var fechamento = await _fechamento.CalcularAsync(auditorId, inicio, fim, ct);
        var estoque = await _estoque.CalcularAsync(auditorId, fim, ct);
        var ranking = await _ranking.CalcularAsync(auditorId, inicio, fim, ct);

        var fatos = MontadorFatosResumo.Montar(inicio, fim, fechamento, estoque, ranking);
        var template = fatos.Template();

        if (!_groq.Disponivel || !_opt.EnviarValoresParaIa)
            return new ResumoPeriodoDto(template, false, fatos);

        for (var tentativa = 1; tentativa <= _opt.TentativasPorLote; tentativa++)
        {
            try
            {
                var resposta = await _groq.CompletarJsonAsync(
                    Prompt,
                    $"<dados>\n{JsonSerializer.Serialize(fatos, JsonOpts)}\n</dados>",
                    "resumo_periodo",
                    Schema,
                    maxTokens: 700,
                    ct);

                var saida = JsonSerializer.Deserialize<Saida>(resposta.Conteudo, JsonOpts);

                if (ValidadorTranscricao.EhValida(saida?.Resumo, fatos.ValoresPermitidos(), 40, 900))
                    return new ResumoPeriodoDto(saida!.Resumo.Trim(), true, fatos);

                _log.LogWarning("Resumo do período rejeitado na validação (tentativa {Tentativa}).", tentativa);
            }
            catch (GroqApiException ex)
            {
                _log.LogWarning("Falha na Groq (tentativa {Tentativa}): {Mensagem}", tentativa, ex.Message);
                if (!ex.Repetivel) break;
                if (tentativa < _opt.TentativasPorLote)
                    await Task.Delay(TimeSpan.FromSeconds(Math.Min(5, Math.Pow(2, tentativa - 1))), ct);
            }
            catch (GroqOutputException ex)
            {
                _log.LogWarning("Saída inválida da Groq (tentativa {Tentativa}): {Mensagem}", tentativa, ex.Message);
            }
            catch (JsonException ex)
            {
                _log.LogWarning("JSON fora do esperado (tentativa {Tentativa}): {Mensagem}", tentativa, ex.Message);
            }
        }

        return new ResumoPeriodoDto(template, false, fatos);
    }

    private sealed class Saida
    {
        [JsonPropertyName("resumo")] public string Resumo { get; set; } = string.Empty;
    }
}