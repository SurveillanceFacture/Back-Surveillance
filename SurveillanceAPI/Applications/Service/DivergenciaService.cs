using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Correcao;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Dto.DivergenciaDto;
using SurveillanceAPI.Dto.UsuarioDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Service;

public class DivergenciaService
{
    private readonly AppDbContext _db;

    public DivergenciaService(AppDbContext db) => _db = db;

    private IQueryable<Divergencia> DoAuditor(Guid usuarioId) =>
        _db.Divergencias
            .AsNoTracking()
            .Where(d => d.Comparacao.Loja.AuditorUsuarioId == usuarioId)
            .Where(d => !_db.EventosFiscais.Any(e =>
                e.AuditorUsuarioId == usuarioId
                && e.TipoEvento == EventoFiscalRegistro.Cancelamento
                && e.Chave == d.Comparacao.ChaveDocumento));

    public async Task<PaginaDto<DivergenciaListaItemDto>> ListarAsync(
        FiltroDivergenciaDto filtro, Guid usuarioId, CancellationToken ct)
    {
        var query = DoAuditor(usuarioId);

        if (filtro.LojaId.HasValue)
            query = query.Where(d => d.Comparacao.LojaId == filtro.LojaId.Value);

        if (filtro.Gravidade.HasValue)
            query = query.Where(d => d.Gravidade == filtro.Gravidade.Value);

        if (filtro.Status.HasValue)
            query = query.Where(d => d.Status == filtro.Status.Value);

        if (filtro.DataInicio.HasValue)
        {
            var inicio = filtro.DataInicio.Value;
            query = query.Where(d => d.DataDeteccao >= inicio);
        }

        if (filtro.DataFim.HasValue)
        {
            var fim = filtro.DataFim.Value.TimeOfDay == TimeSpan.Zero
                ? filtro.DataFim.Value.Date.AddDays(1)
                : filtro.DataFim.Value;
            query = query.Where(d => d.DataDeteccao < fim);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim();
            var chave = ChaveDfe.Normalizar(termo);
            var cnpj = Loja.NormalizarCnpj(termo);
            int? numero = int.TryParse(termo, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;

            query = query.Where(d =>
                (chave.Length > 0 && d.Comparacao.ChaveDocumento.Contains(chave))
                || (numero != null && d.Comparacao.NumeroNota == numero)
                || (cnpj.Length > 0 && d.Comparacao.CnpjEmitente != null && d.Comparacao.CnpjEmitente.Contains(cnpj)));
        }

        var total = await query.CountAsync(ct);

        var itens = await query
            .OrderByDescending(d => d.DataDeteccao)
            .ThenByDescending(d => d.DivergenciaId)
            .Skip((filtro.Pagina - 1) * filtro.Tamanho)
            .Take(filtro.Tamanho)
            .Select(d => new DivergenciaListaItemDto
            {
                DivergenciaId = d.DivergenciaId,
                ComparacaoId = d.ComparacaoId,
                LojaId = d.Comparacao.LojaId,
                Gravidade = d.Gravidade,
                Status = d.Status,
                Campo = d.CampoComparado,
                NumeroItem = d.NumeroItem??0,
                Ean = d.Ean,
                NumeroNota = d.Comparacao.NumeroNota,
                CnpjEmitente = d.Comparacao.CnpjEmitente,
                NomeEmitente = d.Comparacao.NomeEmitente,
                ChaveAcesso = d.Comparacao.ChaveDocumento,
                Cfop = d.Cfop,
                DataDeteccao = d.DataDeteccao,
                Tipo = d.Tipo,
                ImpactoFinanceiro = d.ImpactoFinanceiro,
                ImpactoUnidades = d.ImpactoUnidades,
                PorQueImporta = d.PorQueImporta
            })
            .ToListAsync(ct);

        return new PaginaDto<DivergenciaListaItemDto>
        {
            Itens = itens,
            Pagina = filtro.Pagina,
            Tamanho = filtro.Tamanho,
            Total = total
        };
    }

    public async Task<DivergenciaDetalheDto> ObterAsync(long id, Guid usuarioId, CancellationToken ct)
    {
        var dto = await DoAuditor(usuarioId)
            .Where(d => d.DivergenciaId == id)
            .Select(d => new DivergenciaDetalheDto
            {
                DivergenciaId = d.DivergenciaId,
                ComparacaoId = d.ComparacaoId,
                LojaId = d.Comparacao.LojaId,
                LojaRazaoSocial = d.Comparacao.Loja.RazaoSocial,
                Gravidade = d.Gravidade,
                Status = d.Status,
                Campo = d.CampoComparado,
                NumeroItem = d.NumeroItem??0,
                CodigoProduto = d.CodigoProduto,
                Ean = d.Ean,
                NumeroNota = d.Comparacao.NumeroNota,
                Serie = d.Comparacao.Serie,
                ValorTotalNota = d.Comparacao.ValorTotalNota,
                CnpjEmitente = d.Comparacao.CnpjEmitente,
                NomeEmitente = d.Comparacao.NomeEmitente,
                ChaveAcesso = d.Comparacao.ChaveDocumento,
                Cfop = d.Cfop,
                DataDeteccao = d.DataDeteccao,
                Tipo = d.Tipo,
                ImpactoFinanceiro = d.ImpactoFinanceiro,
                ImpactoUnidades = d.ImpactoUnidades,
                PorQueImporta = d.PorQueImporta,
                ValorXml = d.ValorXml,
                ValorErp = d.ValorJson,
                Transcricao = d.Transcricao,
                TranscricaoGeradaPorIa = d.TranscricaoGeradaPorIa,
                Observacao = d.Observacao,
                DataResolucao = d.DataResolucao,
                Historico = d.Historico
                    .OrderBy(h => h.DataAlteracao)
                    .Select(h => new HistoricoDivergenciaDto
                    {
                        StatusAnterior = h.StatusAnterior,
                        StatusNovo = h.StatusNovo,
                        Usuario = h.Usuario.NomeUsuario,
                        Observacao = h.Observacao,
                        DataAlteracao = h.DataAlteracao
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new DomainException.NaoEncontradoException("Divergência não encontrada.");

        dto.Diferenca = CalcularDiferenca(dto.ValorXml, dto.ValorErp);
        return dto;
    }



    public async Task<DivergenciaDetalheDto> IniciarRevisaoAsync(long id, Guid usuarioId, CancellationToken ct)
    {
        var d = await CarregarParaAlterarAsync(id, usuarioId, ct);
        d.IniciarAnalise(usuarioId);
        d.Comparacao.RecalcularStatus();
        await _db.SaveChangesAsync(ct);
        return await ObterAsync(id, usuarioId, ct);
    }

    public async Task<DivergenciaDetalheDto> ResolverAsync(long id, Guid usuarioId, string observacao, CancellationToken ct)
    {
        var d = await CarregarParaAlterarAsync(id, usuarioId, ct);
        d.Resolver(usuarioId, observacao.Trim());
        d.Comparacao.RecalcularStatus();
        await _db.SaveChangesAsync(ct);
        return await ObterAsync(id, usuarioId, ct);
    }

    public async Task<DivergenciaDetalheDto> JustificarAsync(long id, Guid usuarioId, string observacao, CancellationToken ct)
    {
        var d = await CarregarParaAlterarAsync(id, usuarioId, ct);
        d.Justificar(usuarioId, observacao.Trim());
        d.Comparacao.RecalcularStatus();
        await _db.SaveChangesAsync(ct);
        return await ObterAsync(id, usuarioId, ct);
    }

    
    private async Task<Divergencia> CarregarParaAlterarAsync(long id, Guid usuarioId, CancellationToken ct) =>
        await _db.Divergencias
            .Include(x => x.Comparacao).ThenInclude(c => c.Divergencias)
            .FirstOrDefaultAsync(x => x.DivergenciaId == id
                                      && x.Comparacao.Loja.AuditorUsuarioId == usuarioId
                                      && x.Comparacao.Loja.StatusLoja, ct)
        ?? throw new DomainException.NaoEncontradoException("Divergência não encontrada.");

    private static decimal? CalcularDiferenca(string? xml, string? erp) =>
        decimal.TryParse(xml, NumberStyles.Number, CultureInfo.InvariantCulture, out var x)
        && decimal.TryParse(erp, NumberStyles.Number, CultureInfo.InvariantCulture, out var e)
            ? Math.Abs(x - e)
            : null;
}
