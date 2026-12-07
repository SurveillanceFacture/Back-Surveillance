using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.UploadDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Upload;

public class ErpService
{
    public const int TamanhoMaximoBytes = 20_000_000;
    private const int MaximoLancamentos = 200_000;

    private static readonly Regex FormatoCompetencia =
        new(@"^\d{4}-(0[1-9]|1[0-2])$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;

    public ErpService(AppDbContext db) => _db = db;

    public sealed record ErpLido(MovimentacaoErpDto Erp, string Conteudo);

    public async Task<ErpMesResumoDto> SubstituirAsync(Guid auditorId, Stream arquivo, CancellationToken ct)
    {
        var bytes = await LerLimitadoAsync(arquivo, ct);
        var lido = LerEValidar(bytes);
        var erp = lido.Erp;

        var loja = await ResolverLojaAsync(auditorId, erp, ct);
        var competencia = erp.Competencia.Trim();

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lido.Conteudo))).ToLowerInvariant();
        var agora = DateTime.UtcNow;
        var total = erp.Movimentacoes.Count;

        var existente = await _db.ErpMeses
            .FirstOrDefaultAsync(e => e.LojaId == loja.LojaId && e.Competencia == competencia, ct);

        if (existente is null)
            _db.ErpMeses.Add(new ErpMes(loja.LojaId, competencia, lido.Conteudo, hash, total, auditorId, agora));
        else
            existente.Substituir(lido.Conteudo, hash, total, auditorId, agora);

        await _db.SaveChangesAsync(ct);

        return new ErpMesResumoDto
        {
            LojaId = loja.LojaId,
            LojaRazaoSocial = loja.RazaoSocial,
            Competencia = competencia,
            TotalLancamentos = total,
            Entradas = erp.Movimentacoes.Count(m => string.Equals(m.Tipo, "ENTRADA", StringComparison.OrdinalIgnoreCase)),
            Saidas = erp.Movimentacoes.Count(m => string.Equals(m.Tipo, "SAIDA", StringComparison.OrdinalIgnoreCase)),
            IdsRepetidos = erp.Movimentacoes
                .Where(m => !string.IsNullOrWhiteSpace(m.IdLancamento))
                .GroupBy(m => m.IdLancamento, StringComparer.Ordinal)
                .Count(g => g.Count() > 1),
            SubstituiuArquivoAnterior = existente is not null,
            EnviadoEm = agora
        };
    }

    // Lista os meses guardados das lojas do auditor, sem carregar o conteúdo dos arquivos.
    public async Task<IReadOnlyList<ErpMesResumoDto>> ListarAsync(Guid auditorId, CancellationToken ct) =>
        await (from e in _db.ErpMeses.AsNoTracking()
               join l in _db.Lojas.AsNoTracking() on e.LojaId equals l.LojaId
               where (l.AuditorUsuarioId == auditorId || l.GerenteUsuarioId == auditorId)
               orderby l.RazaoSocial, e.Competencia descending
               select new ErpMesResumoDto
               {
                   LojaId = l.LojaId,
                   LojaRazaoSocial = l.RazaoSocial,
                   Competencia = e.Competencia,
                   TotalLancamentos = e.TotalLancamentos,
                   EnviadoEm = e.EnviadoEm
               }).ToListAsync(ct);

    // ---------------- leitura e validação (sem banco) ----------------

    public static ErpLido LerEValidar(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            bytes = bytes[3..];

        if (bytes.Length == 0)
            throw new DomainException("O arquivo do ERP está vazio.");

        MovimentacaoErpDto? erp;
        try
        {
            erp = JsonSerializer.Deserialize<MovimentacaoErpDto>(bytes, Opcoes);
        }
        catch (JsonException)
        {
            throw new DomainException(
                "O arquivo do ERP não é válido: esperado o JSON de movimentações (loja, competencia, movimentacoes).");
        }

        if (erp is null)
            throw new DomainException("O arquivo do ERP está vazio.");

        if (!FormatoCompetencia.IsMatch(erp.Competencia?.Trim() ?? string.Empty))
            throw new DomainException("A competência do ERP deve estar no formato AAAA-MM (ex.: 2026-07).");

        if (string.IsNullOrWhiteSpace(erp.Loja?.Codigo))
            throw new DomainException("O arquivo do ERP não informa o código da loja.");

        if (erp.Movimentacoes is null || erp.Movimentacoes.Count == 0)
            throw new DomainException("O arquivo do ERP não tem nenhuma movimentação.");

        if (erp.Movimentacoes.Count > MaximoLancamentos)
            throw new DomainException($"O arquivo do ERP excede {MaximoLancamentos} movimentações.");

        // O próprio arquivo declara quantas movimentações tem: diferença indica arquivo cortado.
        if (erp.TotalMovimentacoes > 0 && erp.TotalMovimentacoes != erp.Movimentacoes.Count)
            throw new DomainException(
                $"O arquivo do ERP está incompleto: declara {erp.TotalMovimentacoes} movimentações e traz {erp.Movimentacoes.Count}.");

        if (erp.Movimentacoes.Any(m => m is null))
            throw new DomainException("O arquivo do ERP tem movimentação vazia.");

        var tiposInvalidos = erp.Movimentacoes
            .Where(m => !string.Equals(m.Tipo, "ENTRADA", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(m.Tipo, "SAIDA", StringComparison.OrdinalIgnoreCase))
            .Select(m => m.Tipo).Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToList();
        if (tiposInvalidos.Count > 0)
            throw new DomainException($"Tipo de movimentação não reconhecido ({string.Join(", ", tiposInvalidos)}). Use ENTRADA ou SAIDA.");

        if (erp.Movimentacoes.Any(m => m.Itens is null))
            throw new DomainException("O ERP contém movimentação sem a lista itens.");

        return new ErpLido(erp, Encoding.UTF8.GetString(bytes));
    }

    private async Task<Loja> ResolverLojaAsync(Guid auditorId, MovimentacaoErpDto erp, CancellationToken ct)
    {
        var codigo = erp.Loja.Codigo.Trim();

        var lojas = await _db.Lojas
            .Where(l => (l.AuditorUsuarioId == auditorId || l.GerenteUsuarioId == auditorId) && l.StatusLoja)
            .ToListAsync(ct);

        var candidatas = lojas
            .Where(l => string.Equals(l.CodigoErp, codigo, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (candidatas.Count == 0)
            throw new DomainException(
                "Nenhuma loja ativa sua tem o código do ERP informado no arquivo. Cadastre o código ERP na loja.");

        if (candidatas.Count > 1)
            throw new DomainException(
                "Mais de uma loja sua usa o mesmo código do ERP do arquivo. Corrija o código ERP das lojas.");

        var loja = candidatas[0];

        // Formato antigo do arquivo trazia o CNPJ: se vier, tem de bater.
        var cnpj = Loja.NormalizarCnpj(erp.Loja.Cnpj ?? string.Empty);
        if (cnpj.Length > 0 && cnpj != loja.Cnpj)
            throw new DomainException("O CNPJ da loja no arquivo do ERP não confere com a loja.");

        return loja;
    }

    private static async Task<byte[]> LerLimitadoAsync(Stream arquivo, CancellationToken ct)
    {
        using var memoria = new MemoryStream();
        var buffer = new byte[81_920];
        int lidos;

        while ((lidos = await arquivo.ReadAsync(buffer, ct)) > 0)
        {
            if (memoria.Length + lidos > TamanhoMaximoBytes)
                throw new DomainException("O arquivo do ERP excede 20 MB.");

            memoria.Write(buffer, 0, lidos);
        }

        return memoria.ToArray();
    }
}
