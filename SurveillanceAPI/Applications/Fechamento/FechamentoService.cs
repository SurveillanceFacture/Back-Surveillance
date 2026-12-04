using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Fechamento;

// Carrega do banco o que o upload já guardou (notas, cancelamentos e os JSON do ERP) e entrega à conta pura.
public class FechamentoService
{
    private static readonly Regex FormatoCompetencia =
        new(@"^\d{4}-(0[1-9]|1[0-2])$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly AppDbContext _db;
    private readonly LeitorErp _erp;

    public FechamentoService(AppDbContext db, LeitorErp erp)
    {
        _db = db;
        _erp = erp;
    }

    public async Task<ResultadoFechamento> CalcularAsync(
        Guid auditorId, string? inicio, string? fim, CancellationToken ct)
    {
        inicio = Validar(inicio, "inicio");
        fim = Validar(fim, "fim");

        if (inicio is not null && fim is not null && string.CompareOrdinal(inicio, fim) > 0)
            throw new DomainException("O início do período não pode ser depois do fim.");

        var lojas = await _db.Lojas
            .AsNoTracking()
            .Where(l => l.AuditorUsuarioId == auditorId)
            .Select(l => new { l.LojaId, l.RazaoSocial })
            .ToListAsync(ct);

        var nomes = lojas.ToDictionary(l => l.LojaId, l => l.RazaoSocial);
        var idsLojas = nomes.Keys.ToList();

        var notas = (await _db.NotasFiscaisRegistradas
                .AsNoTracking()
                .Where(n => n.AuditorUsuarioId == auditorId && idsLojas.Contains(n.LojaId))
                .Select(n => new
                {
                    n.Chave, n.LojaId, n.Competencia, n.Tipo, n.NumeroNota,
                    n.DataEmissao, n.ValorTotal, n.Copias, n.NaoAutorizada
                })
                .ToListAsync(ct))
            .Select(n => new NotaFechamento(
                n.Chave, n.LojaId, n.Competencia, n.Tipo, n.NumeroNota,
                n.DataEmissao, n.ValorTotal, n.Copias, n.NaoAutorizada))
            .ToList();

        var canceladas = (await _db.EventosFiscais
                .AsNoTracking()
                .Where(e => e.AuditorUsuarioId == auditorId && e.TipoEvento == EventoFiscalRegistro.Cancelamento)
                .Select(e => e.Chave)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var lancamentos = (await _erp.LerAsync(idsLojas, ct))
            .Select(l => new LancamentoFechamento(
                l.Id, l.Chave, l.LojaId, l.Competencia, l.Tipo, l.DataLancamento, l.Valor, l.ParceiroCnpj))
            .ToList();

        return FechamentoCalculo.Calcular(notas, lancamentos, canceladas, nomes, inicio, fim);
    }

    public static string? Validar(string? competencia, string campo)
    {
        if (string.IsNullOrWhiteSpace(competencia)) return null;

        var c = competencia.Trim();
        if (!FormatoCompetencia.IsMatch(c))
            throw new DomainException($"O parâmetro {campo} deve estar no formato AAAA-MM (ex.: 2026-07).");

        return c;
    }
}