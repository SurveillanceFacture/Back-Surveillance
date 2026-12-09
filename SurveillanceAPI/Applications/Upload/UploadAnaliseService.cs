using System.Text;
using System.Text.Json;
using System.Xml.Linq;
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
using static SurveillanceAPI.Applications.Upload.NfeXmlParser;

namespace SurveillanceAPI.Applications.Upload;

public sealed record ArquivoXmlEnviado(string Nome, byte[] Conteudo);

// Recebe XMLs soltos e/ou ZIPs. Eventos (cancelamento) são lidos primeiro; depois cada nota é comparada com o
// ERP guardado da loja e gravada como Comparacao + fato fiscal. Divergência NÃO recusa o arquivo: vira registro.
public class UploadAnaliseService
{
    // Arquivos enviados (um ZIP conta como um). Depois de abrir os ZIPs, o teto é MaximoXmls.
    public const int MaximoArquivos = 200;
    public const int MaximoXmls = 6000;
    public const int TamanhoMaximoArquivo = 2_000_000;
    public const int TamanhoMaximoZip = 60_000_000;
    private const int MesesConsiderados = 12;
    private const int LimiteRespostaDetalhada = 200;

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

    private sealed record NotaPendente(string Nome, byte[] Conteudo);

    private sealed class Contexto
    {
        public required Dictionary<string, Loja> Lojas { get; init; }
        public required HashSet<string> Cancelamentos { get; init; }
        public required Dictionary<string, int> Copias { get; init; }
        public Dictionary<Guid, MovimentacaoErpDto?> Erps { get; } = new();
        public Dictionary<Guid, IReadOnlyCollection<ProdutoCatalogo>> Catalogos { get; } = new();
        public HashSet<string> Vistas { get; } = new(StringComparer.Ordinal);
    }

    public async Task<ResultadoUploadDto> AnalisarAsync(
        Guid auditorId, IReadOnlyList<ArquivoXmlEnviado> enviados, CancellationToken ct)
    {
        if (enviados.Count == 0)
            throw new DomainException("Envie ao menos um XML.");

        if (enviados.Count > MaximoArquivos)
            throw new DomainException($"Envie no máximo {MaximoArquivos} arquivos por vez.");

        var resultados = new List<ArquivoResultadoDto>();

        // 1) Abre os ZIPs. ZIP ruim é recusado sozinho, sem derrubar o resto do envio.
        var xmls = new List<ArquivoXmlEnviado>();
        var ignorados = 0;

        foreach (var arquivo in enviados)
        {
            if (!ExpansorZip.EhZip(arquivo.Conteudo))
            {
                xmls.Add(arquivo);
                continue;
            }

            try
            {
                var expansao = ExpansorZip.Expandir(arquivo.Conteudo);
                xmls.AddRange(expansao.Arquivos);
                ignorados += expansao.Ignorados;
            }
            catch (DomainException ex)
            {
                resultados.Add(Recusado(NomeSeguro(arquivo.Nome), ex.Message));
            }
        }

        if (xmls.Count > MaximoXmls)
            throw new DomainException($"O envio tem mais de {MaximoXmls} XMLs. Divida em partes.");

        var lojas = (await _db.Lojas
                .AsNoTracking()
                .Where(l => l.AuditorUsuarioId == auditorId && l.StatusLoja)
                .ToListAsync(ct))
            .ToDictionary(l => l.Cnpj, StringComparer.Ordinal);

        // 2) Primeira passada: eventos são gravados agora; notas ficam na fila e têm as cópias contadas.
        var eventosConhecidos = (await _db.EventosFiscais
                .AsNoTracking()
                .Where(e => e.AuditorUsuarioId == auditorId)
                .Select(e => e.Chave + "|" + e.TipoEvento)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var pendentes = new List<NotaPendente>();
        var copias = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var xml in xmls)
        {
            ct.ThrowIfCancellationRequested();
            var nome = NomeSeguro(xml.Nome);

            try
            {
                if (xml.Conteudo.Length == 0) throw new DomainException("O arquivo está vazio.");
                if (xml.Conteudo.Length > TamanhoMaximoArquivo) throw new DomainException("O arquivo excede 2 MB.");

                XDocument documento;
                using (var stream = new MemoryStream(xml.Conteudo))
                    documento = Carregar(stream);

                switch (Classificar(documento))
                {
                    case TipoDocumentoXml.Evento:
                        resultados.Add(await RegistrarEventoAsync(auditorId, nome, documento, eventosConhecidos, ct));
                        break;

                    case TipoDocumentoXml.Nota:
                    {
                        var chave = ChaveDoDocumento(documento);
                        copias[chave] = copias.GetValueOrDefault(chave) + 1;
                        pendentes.Add(new NotaPendente(nome, xml.Conteudo));
                        break;
                    }

                    default:
                        throw new DomainException("O arquivo não é uma NF-e, uma NFC-e nem um evento fiscal.");
                }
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
                _log.LogError(ex, "Falha inesperada ao ler um arquivo do upload.");
                _db.ChangeTracker.Clear();
                resultados.Add(Recusado(nome, "Falha inesperada ao ler este arquivo."));
            }
        }

        // 3) Segunda passada: notas, já sabendo quais foram canceladas por evento (deste envio ou de antes).
        var contexto = new Contexto
        {
            Lojas = lojas,
            Copias = copias,
            Cancelamentos = (await _db.EventosFiscais
                    .AsNoTracking()
                    .Where(e => e.AuditorUsuarioId == auditorId && e.TipoEvento == EventoFiscalRegistro.Cancelamento)
                    .Select(e => e.Chave)
                    .ToListAsync(ct))
                .ToHashSet(StringComparer.Ordinal)
        };

        foreach (var pendente in pendentes)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                resultados.Add(await ProcessarNotaAsync(auditorId, pendente, contexto, ct));
            }
            catch (DomainException ex)
            {
                _db.ChangeTracker.Clear();
                resultados.Add(Recusado(pendente.Nome, ex.Message));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Detalhe técnico só no log: a mensagem ao auditor não revela nada do servidor nem do arquivo.
                _log.LogError(ex, "Falha inesperada ao analisar um XML do upload.");
                _db.ChangeTracker.Clear();
                resultados.Add(Recusado(pendente.Nome,
                        $"[DEBUG] {ex.GetType().Name}: {ex.Message} | {ex.InnerException?.Message} | {ex.StackTrace?.Split('\n').FirstOrDefault()}"));
            }
        }

        var resumido = resultados.Count > LimiteRespostaDetalhada;

        return new ResultadoUploadDto
        {
            TotalArquivos = resultados.Count,
            Conformes = resultados.Count(r => r.Situacao == "Conforme"),
            ComDivergencias = resultados.Count(r => r.Situacao == "ComDivergencias"),
            Recusados = resultados.Count(r => r.Situacao == "Recusado"),
            Duplicados = resultados.Count(r => r.Situacao == "Duplicado"),
            JaAnalisadas = resultados.Count(r => r.Situacao == "JaAnalisada"),
            EventosRegistrados = resultados.Count(r => r.Situacao == "EventoRegistrado"),
            Ignorados = ignorados,
            Resumido = resumido,
            Arquivos = resumido
                ? resultados.Where(r => r.Situacao != "Conforme").Select(r => r.SemDetalhes()).ToList()
                : resultados
        };
    }

    private async Task<ArquivoResultadoDto> RegistrarEventoAsync(
        Guid auditorId, string nome, XDocument documento, HashSet<string> conhecidos, CancellationToken ct)
    {
        var evento = EventoXmlParser.Converter(documento);

        if (!conhecidos.Add(evento.Chave + "|" + evento.TipoEvento))
            return new ArquivoResultadoDto
            {
                Arquivo = nome,
                Situacao = "Duplicado",
                ChaveAcesso = evento.Chave,
                Motivo = "Este evento já foi registrado."
            };

        _db.EventosFiscais.Add(new EventoFiscalRegistro(
            auditorId, evento.Chave, evento.TipoEvento, evento.DataEvento.DateTime,
            evento.Protocolo, evento.CStat, DateTime.UtcNow));
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        return new ArquivoResultadoDto
        {
            Arquivo = nome,
            Situacao = "EventoRegistrado",
            ChaveAcesso = evento.Chave,
            Resumo = evento.TipoEvento == EventoFiscalRegistro.Cancelamento
                ? "Cancelamento registrado. Reenvie a nota para ela ser reavaliada."
                : $"Evento {evento.TipoEvento} registrado."
        };
    }

    private async Task<ArquivoResultadoDto> ProcessarNotaAsync(
        Guid auditorId, NotaPendente pendente, Contexto ctx, CancellationToken ct)
    {
        NotaFiscalDto nota;
        using (var stream = new MemoryStream(pendente.Conteudo))
            nota = Ler(stream);

        var chave = ChaveDfe.Normalizar(nota.ChaveAcesso);

        if (!ctx.Vistas.Add(chave))
            return new ArquivoResultadoDto
            {
                Arquivo = pendente.Nome,
                Situacao = "Duplicado",
                ChaveAcesso = chave,
                NumeroNota = nota.NumeroNota,
                Motivo = "Cópia de uma nota já analisada neste envio. Conta só como cópia no fechamento."
            };

        if (!ctx.Lojas.TryGetValue(Loja.NormalizarCnpj(nota.CnpjDaLoja), out var loja))
            throw new DomainException(
                "Nenhuma loja ativa sua tem o CNPJ desta nota (destinatário numa NF-e, emitente numa NFC-e).");

        if (!ctx.Erps.TryGetValue(loja.LojaId, out var erp))
        {
            erp = await CarregarErpAsync(loja.LojaId, ct);
            ctx.Erps[loja.LojaId] = erp;
        }

        if (erp is null)
            throw new DomainException(
                $"Não há arquivo do ERP guardado para a loja {loja.RazaoSocial}. Envie o ERP do mês primeiro.");

        if (!ctx.Catalogos.TryGetValue(loja.LojaId, out var produtos))
        {
            produtos = await _catalogo.ObterProdutosAsync(auditorId, loja.LojaId, ct);
            ctx.Catalogos[loja.LojaId] = produtos;
        }
        if (produtos.Count == 0)
            throw new DomainException($"A loja {loja.RazaoSocial} ainda não tem catálogo. Envie o catálogo desta loja.");
        var produtosPorEan = RegistroFiscal.PorEan(produtos);

        // Análise anterior desta nota: só dá para trocar se ninguém começou a tratá-la.
        var anteriores = await _db.Comparacoes
            .Include(c => c.Divergencias)
            .Where(c => c.LojaId == loja.LojaId && c.ChaveDocumento == chave)            
            .ToListAsync(ct);

        if (anteriores.Count > 0)
        {
            var comparacaoIds = anteriores.Select(c => c.ComparacaoId).ToList();
            var divergenciaIds = anteriores.SelectMany(c => c.Divergencias).Select(d => d.DivergenciaId).ToList();

            var emTratamento =
                anteriores.Any(c => c.Divergencias.Any(d => d.Status != StatusDivergencia.Aberta))
    || await _db.HistoricosDivergencia.AnyAsync(h => divergenciaIds.Contains(h.DivergenciaId), ct) 
    || await _db.CorrecoesErp.AnyAsync(c => comparacaoIds.Contains(c.ComparacaoId), ct);

            if (emTratamento)
            {
                _db.ChangeTracker.Clear();
                return new ArquivoResultadoDto
                {
                    Arquivo = pendente.Nome,
                    Situacao = "JaAnalisada",
                    ChaveAcesso = chave,
                    NumeroNota = nota.NumeroNota,
                    LojaRazaoSocial = loja.RazaoSocial,
                    Motivo = "Esta nota já foi analisada e tem divergências em tratamento. A análise anterior foi mantida."
                };
            }
        }

        var cancelada = !nota.NaoAutorizada && ctx.Cancelamentos.Contains(chave);
        if (cancelada) nota = nota.ComoCancelada();

        var analise = ComposicaoAnalise.Compor(nota, erp, produtos, _analisador);
        var transcricao = await _transcritor.TranscreverAsync(analise, ct);
        var hash = CorrecaoService.HashNota(nota);

        var comparacao = new Comparacao(
            loja.LojaId, auditorId, chave, hash,
            nota.NumeroNota, nota.Serie, Loja.NormalizarCnpj(nota.CnpjEmitente), nota.ValorTotal,
            nota.DataEmissao, transcricao.Resumo, transcricao.ResumoPorIa, nota.NomeEmitente);

        var divergencias = new List<DivergenciaUploadDto>(analise.Divergencias.Count);

        for (var i = 0; i < analise.Divergencias.Count; i++)
        {
            var a = analise.Divergencias[i];
            var d = a.Divergencia;
            var itemNota = nota.Itens.FirstOrDefault(x => x.NumeroItem == d.NumeroItem);
            var gravidade = GravidadeParser.Converter(d.Gravidade);

            var tipo = ClassificacaoDivergencia.Tipo(d);
            var porQueImporta = ClassificacaoDivergencia.PorQueImporta(tipo);

            comparacao.AdicionarDivergencia(
                d.NumeroItem ?? 0, d.CodigoProduto, d.Ean, d.CampoComparado,
                d.ValorXML, d.ValorERP, gravidade, itemNota?.CFOP,
                transcricao.Itens[i].Texto, transcricao.Itens[i].PorIa, a.MotivoSemCorrecao,
                tipo: tipo,
                impactoFinanceiro: a.ImpactoFinanceiro,
                impactoUnidades: a.ImpactoUnidades,
                porQueImporta: porQueImporta);

            divergencias.Add(new DivergenciaUploadDto
            {
                NumeroItem = d.NumeroItem,
                Ean = d.Ean,
                Campo = d.CampoComparado,
                Gravidade = gravidade.ToString(),
                Transcricao = transcricao.Itens[i].Texto,
                MotivoSemCorrecao = a.MotivoSemCorrecao,
                Tipo = tipo,
                ImpactoFinanceiro = a.ImpactoFinanceiro,
                ImpactoUnidades = a.ImpactoUnidades,
                PorQueImporta = porQueImporta
            });
        }

        // Troca a análise antiga (toda em Aberta, sem histórico) pela nova.
        foreach (var antiga in anteriores)
        {
            _db.Divergencias.RemoveRange(antiga.Divergencias.ToList());
            _db.Comparacoes.Remove(antiga);
        }

        _db.Comparacoes.Add(comparacao);

        // Fato fiscal: atualiza no lugar se a nota já existia (evita colidir com o índice único).
        var novo = RegistroFiscal.Montar(
            nota, loja.LojaId, auditorId, hash, ctx.Copias.GetValueOrDefault(chave, 1),
            produtosPorEan, DateTime.UtcNow);

        var existente = await _db.NotasFiscaisRegistradas
            .Include(r => r.Itens)
            .FirstOrDefaultAsync(r => r.LojaId == loja.LojaId && r.Chave == chave, ct);

        if (existente is null)
        {
            _db.NotasFiscaisRegistradas.Add(novo);
        }
        else
        {
            _db.RemoveRange(existente.Itens.ToList());
            existente.SubstituirPor(novo);
        }

        await _db.SaveChangesAsync(ct);

        var resultado = new ArquivoResultadoDto
        {
            Arquivo = pendente.Nome,
            Situacao = divergencias.Count == 0 ? "Conforme" : "ComDivergencias",
            ComparacaoId = comparacao.ComparacaoId,
            ChaveAcesso = chave,
            NumeroNota = nota.NumeroNota,
            LojaRazaoSocial = loja.RazaoSocial,
            Resumo = transcricao.Resumo,
            TotalDivergencias = divergencias.Count,
            Divergencias = divergencias
        };

        // Sem isso o ChangeTracker cresce a cada nota e um ZIP de milhares fica quadrático.
        _db.ChangeTracker.Clear();
        return resultado;
    }

    // Une os meses guardados da loja: uma nota emitida num mês costuma ser lançada no seguinte.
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

    // O nome vem do cliente e volta na resposta: só o nome do arquivo, curto, sem caracteres de controle.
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