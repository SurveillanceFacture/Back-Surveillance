using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Catalogo;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.Xml;
using SurveillanceAPI.Dto.UploadDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Upload;

public sealed record ArquivoXmlEnviado(string Nome, byte[] Conteudo);

public class UploadAnaliseService
{
    public const int MaximoArquivos = 200;
    public const int TamanhoMaximoArquivo = 2_000_000;
    private const int MesesConsiderados = 12;

    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;
    private readonly AnalisadorDocumento _analisador;
    private readonly CatalogoService _catalogo;
    private readonly TranscritorSomenteTemplate _transcritor;
    private readonly ILogger<UploadAnaliseService> _log;

    public UploadAnaliseService(
        AppDbContext db,
        AnalisadorDocumento analisador,
        CatalogoService catalogo,
        TranscritorSomenteTemplate transcritor,
        ILogger<UploadAnaliseService> log)
    {
        _db = db;
        _analisador = analisador;
        _catalogo = catalogo;
        _transcritor = transcritor;
        _log = log;
    }

    public async Task<ResultadoUploadDto> AnalisarAsync(
        Guid auditorId, IReadOnlyList<ArquivoXmlEnviado> arquivos, CancellationToken ct)
    {
        if (arquivos.Count == 0)
            throw new DomainException("Envie ao menos um XML.");

        if (arquivos.Count > MaximoArquivos)
            throw new DomainException($"Envie no máximo {MaximoArquivos} XMLs por vez.");

        var produtos = await _catalogo.ObterProdutosAsync(auditorId, ct);
        if (produtos.Count == 0)
            throw new DomainException("Envie o catálogo de produtos antes de analisar notas.");

        var lojas = (await _db.Lojas
                .Where(l => l.AuditorUsuarioId == auditorId && l.StatusLoja)
                .ToListAsync(ct))
            .ToDictionary(l => l.Cnpj, StringComparer.Ordinal);

        var erpsPorLoja = new Dictionary<Guid, MovimentacaoErpDto?>();
        var chavesVistas = new HashSet<string>(StringComparer.Ordinal);
        var resultados = new List<ArquivoResultadoDto>(arquivos.Count);

        foreach (var arquivo in arquivos)
        {
            ct.ThrowIfCancellationRequested();
            var nome = NomeSeguro(arquivo.Nome);

            try
            {
                resultados.Add(await ProcessarAsync(
                    auditorId, nome, arquivo.Conteudo, produtos, lojas, erpsPorLoja, chavesVistas, ct));
            }
            catch (DomainException ex)
            {
                resultados.Add(Recusado(nome, ex.Message));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Falha inesperada ao analisar um XML do upload.");
                _db.ChangeTracker.Clear();
                resultados.Add(Recusado(nome, "Falha inesperada ao analisar este arquivo."));
            }
        }

        return new ResultadoUploadDto
        {
            TotalArquivos = resultados.Count,
            Conformes = resultados.Count(r => r.Situacao == "Conforme"),
            ComDivergencias = resultados.Count(r => r.Situacao == "ComDivergencias"),
            Recusados = resultados.Count(r => r.Situacao == "Recusado"),
            Arquivos = resultados
        };
    }

    private async Task<ArquivoResultadoDto> ProcessarAsync(
        Guid auditorId,
        string nome,
        byte[] conteudo,
        IReadOnlyCollection<ProdutoCatalogo> produtos,
        Dictionary<string, Loja> lojas,
        Dictionary<Guid, MovimentacaoErpDto?> erpsPorLoja,
        HashSet<string> chavesVistas,
        CancellationToken ct)
    {
        if (conteudo.Length == 0)
            throw new DomainException("O arquivo está vazio.");

        if (conteudo.Length > TamanhoMaximoArquivo)
            throw new DomainException("O arquivo excede 2 MB.");

        NotaFiscalDto nota;
        using (var stream = new MemoryStream(conteudo))
            nota = NfeXmlParser.Ler(stream);

        if (!lojas.TryGetValue(Loja.NormalizarCnpj(nota.CnpjDaLoja), out var loja))
            throw new DomainException(
                "Nenhuma loja ativa sua tem o CNPJ desta nota (destinatário numa NF-e, emitente numa NFC-e).");

        var chave = ChaveDfe.Normalizar(nota.ChaveAcesso);
        if (!chavesVistas.Add(chave))
            throw new DomainException("Esta nota aparece mais de uma vez neste envio.");

        if (!erpsPorLoja.TryGetValue(loja.LojaId, out var erp))
        {
            erp = await CarregarErpAsync(loja.LojaId, ct);
            erpsPorLoja[loja.LojaId] = erp;
        }

        if (erp is null)
            throw new DomainException(
                $"Não há arquivo do ERP guardado para a loja {loja.RazaoSocial}. Envie o ERP do mês primeiro.");

        var analise = ComposicaoAnalise.Compor(nota, erp, produtos, _analisador);
        var transcricao = await _transcritor.TranscreverAsync(analise, ct);

        var comparacao = new Comparacao(
            loja.LojaId, auditorId, chave, CorrecaoService.HashNota(nota),
            nota.NumeroNota, nota.Serie, Loja.NormalizarCnpj(nota.CnpjEmitente), nota.ValorTotal,
            nota.DataEmissao, transcricao.Resumo, transcricao.ResumoPorIa, nota.NomeEmitente);

        var divergencias = new List<DivergenciaUploadDto>(analise.Divergencias.Count);

        for (var i = 0; i < analise.Divergencias.Count; i++)
        {
            var a = analise.Divergencias[i];
            var d = a.Divergencia;
            var itemNota = nota.Itens.FirstOrDefault(x => x.NumeroItem == d.NumeroItem);
            var gravidade = GravidadeParser.Converter(d.Gravidade);

            comparacao.AdicionarDivergencia(
                d.NumeroItem ?? 0, d.CodigoProduto, d.Ean, d.CampoComparado,
                d.ValorXML, d.ValorERP, gravidade, itemNota?.CFOP,
                transcricao.Itens[i].Texto, transcricao.Itens[i].PorIa, a.MotivoSemCorrecao);

            divergencias.Add(new DivergenciaUploadDto
            {
                NumeroItem = d.NumeroItem,
                Ean = d.Ean,
                Campo = d.CampoComparado,
                Gravidade = gravidade.ToString(),
                Transcricao = transcricao.Itens[i].Texto,
                MotivoSemCorrecao = a.MotivoSemCorrecao
            });
        }

        _db.Comparacoes.Add(comparacao);
        await _db.SaveChangesAsync(ct);

        return new ArquivoResultadoDto
        {
            Arquivo = nome,
            Situacao = divergencias.Count == 0 ? "Conforme" : "ComDivergencias",
            ComparacaoId = comparacao.ComparacaoId,
            ChaveAcesso = chave,
            NumeroNota = nota.NumeroNota,
            LojaRazaoSocial = loja.RazaoSocial,
            Resumo = transcricao.Resumo,
            TotalDivergencias = divergencias.Count,
            Divergencias = divergencias
        };
    }

    private async Task<MovimentacaoErpDto?> CarregarErpAsync(Guid lojaId, CancellationToken ct)
    {
        var meses = await _db.ErpMeses
            .AsNoTracking()
            .Where(e => e.LojaId == lojaId)
            .OrderByDescending(e => e.Competencia)
            .Take(MesesConsiderados)
            .Select(e => e.Conteudo)
            .ToListAsync(ct);

        if (meses.Count == 0) return null;

        var movimentacoes = new List<LancamentoMovimentacaoDto>();
        LojaDto? loja = null;

        foreach (var conteudo in meses)
        {
            var mes = JsonSerializer.Deserialize<MovimentacaoErpDto>(conteudo, Opcoes);
            if (mes is null) continue;

            loja ??= mes.Loja;
            movimentacoes.AddRange(mes.Movimentacoes);
        }

        return new MovimentacaoErpDto { Loja = loja ?? new LojaDto(), Movimentacoes = movimentacoes };
    }

    private static ArquivoResultadoDto Recusado(string nome, string motivo) => new()
    {
        Arquivo = nome,
        Situacao = "Recusado",
        Motivo = motivo
    };

    private static string NomeSeguro(string? nome)
    {
        var simples = Path.GetFileName((nome ?? string.Empty).Replace('\\', '/'));
        var sb = new StringBuilder();

        foreach (var c in simples)
        {
            if (!char.IsControl(c)) sb.Append(c);
            if (sb.Length >= 80) break;
        }

        return sb.Length == 0 ? "(sem nome)" : sb.ToString();
    }
}
