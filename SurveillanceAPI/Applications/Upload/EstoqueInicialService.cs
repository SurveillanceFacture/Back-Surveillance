using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.UploadDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;

namespace SurveillanceAPI.Applications.Upload;

public sealed class EstoqueInicialService
{
    public const int TamanhoMaximoBytes = 20_000_000;
    private const int MaximoLojas = 500;
    private const int MaximoItensPorLoja = 100_000;
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);
    private readonly AppDbContext _db;

    public EstoqueInicialService(AppDbContext db) => _db = db;

    public async Task<EstoqueInicialResumoDto> ImportarAsync(Guid auditorId, Stream arquivo, CancellationToken ct)
    {
        var bytes = await LerLimitadoAsync(arquivo, ct);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            bytes = bytes[3..];

        EstoqueInicialDto dto;
        try
        {
            dto = JsonSerializer.Deserialize<EstoqueInicialDto>(bytes, Opcoes)
                  ?? throw new DomainException("O arquivo de estoque inicial está vazio.");
        }
        catch (JsonException)
        {
            throw new DomainException("O estoque inicial não é um JSON válido (data_referencia, unidade e lojas).");
        }

        ValidarEstrutura(dto);
        var lojasAuditor = await _db.Lojas.AsNoTracking()
            .Where(l => (l.AuditorUsuarioId == auditorId || l.GerenteUsuarioId == auditorId) && l.StatusLoja && l.CodigoErp != null)
            .ToListAsync(ct);

        var codigoNoArquivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var idsNoArquivo = new HashSet<Guid>();
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var agora = DateTime.UtcNow;
        var preparados = new List<(Loja Loja, List<(string Codigo, decimal Quantidade)> Itens, int SemCatalogo, int UnidadeDivergente, decimal Total)>();

        // Valida todas as lojas e produtos antes de iniciar a transação.
        foreach (var dadosLoja in dto.Lojas)
        {
            if (dadosLoja is null) throw new DomainException("O arquivo contém uma entrada de loja vazia.");
            var codigoLoja = (dadosLoja.Loja ?? string.Empty).Trim();
            if (codigoLoja.Length is 0 or > 20) throw new DomainException("Código de loja vazio ou inválido.");
            if (!codigoNoArquivo.Add(codigoLoja)) throw new DomainException($"A loja {codigoLoja} aparece mais de uma vez.");

            var candidatas = lojasAuditor.Where(l => string.Equals(l.CodigoErp, codigoLoja, StringComparison.OrdinalIgnoreCase)).ToList();
            if (candidatas.Count == 0) throw new DomainException($"A loja {codigoLoja} não está cadastrada/ativa para este auditor. Configure CodigoErp.");
            if (candidatas.Count > 1) throw new DomainException($"O código ERP {codigoLoja} está associado a mais de uma loja.");
            var loja = candidatas[0];
            if (!idsNoArquivo.Add(loja.LojaId)) throw new DomainException($"A loja {codigoLoja} aparece mais de uma vez.");

            var itens = dadosLoja.Itens ?? new List<ItemEstoqueDto>();
            if (itens.Count == 0) throw new DomainException($"A loja {codigoLoja} não possui itens.");
            if (itens.Count > MaximoItensPorLoja) throw new DomainException($"A loja {codigoLoja} excede o limite de itens.");
            var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in itens)
            {
                if (item is null) throw new DomainException($"A loja {codigoLoja} contém item vazio.");
                var codigo = (item.CodigoProduto ?? string.Empty).Trim();
                if (codigo.Length is 0 or > 30) throw new DomainException($"A loja {codigoLoja} contém código de produto inválido.");
                if (!codigos.Add(codigo)) throw new DomainException($"Produto {codigo} repetido no estoque da loja {codigoLoja}.");
                if (Math.Abs(item.Quantidade) > 1_000_000_000m)
                    throw new DomainException($"Quantidade fora do limite permitido para o produto {codigo} da loja {codigoLoja}.");
            }

            var catalogo = await _db.CatalogoProdutos.AsNoTracking()
                .Where(p => p.LojaId == loja.LojaId)
                .Select(p => new { p.Codigo, p.UnidadeEstoque }).ToListAsync(ct);
            var porCodigo = catalogo.ToDictionary(p => p.Codigo, p => p.UnidadeEstoque, StringComparer.OrdinalIgnoreCase);
            var semCatalogo = itens.Count(i => !porCodigo.ContainsKey(i.CodigoProduto.Trim()));
            var unidadeDivergente = itens.Count(i => porCodigo.TryGetValue(i.CodigoProduto.Trim(), out var u)
                && !string.Equals(u, dto.Unidade.Trim(), StringComparison.OrdinalIgnoreCase));

            preparados.Add((loja, itens.Select(i => (i.CodigoProduto.Trim(), i.Quantidade)).ToList(),
                semCatalogo, unidadeDivergente, itens.Sum(i => i.Quantidade)));
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var resultados = new List<EstoqueInicialLojaResumoDto>();
        foreach (var preparado in preparados)
        {
            var existente = await _db.EstoquesIniciais.Include(e => e.Itens)
                .FirstOrDefaultAsync(e => e.LojaId == preparado.Loja.LojaId && e.DataReferencia == dto.DataReferencia, ct);
            var substituiu = existente is not null;
            var snapshotId = existente?.EstoqueInicialId ?? Guid.NewGuid();
            var novosItens = preparado.Itens.Select(i => new EstoqueInicialItem(snapshotId, i.Codigo, i.Quantidade)).ToList();
            if (existente is null)
                _db.EstoquesIniciais.Add(new EstoqueInicial(snapshotId, preparado.Loja.LojaId, dto.DataReferencia,
                    dto.Unidade.Trim().ToUpperInvariant(), hash, auditorId, agora, novosItens));
            else
            {
                _db.EstoqueInicialItens.RemoveRange(existente.Itens);
                existente.Substituir(dto.DataReferencia, dto.Unidade.Trim().ToUpperInvariant(), hash, auditorId, agora, novosItens);
            }

            resultados.Add(new EstoqueInicialLojaResumoDto
            {
                LojaId = preparado.Loja.LojaId,
                Loja = preparado.Loja.RazaoSocial,
                TotalItens = preparado.Itens.Count,
                TotalUnidades = preparado.Total,
                ProdutosNaoCatalogados = preparado.SemCatalogo,
                UnidadesDivergentes = preparado.UnidadeDivergente,
                SubstituiuSnapshotAnterior = substituiu
            });
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new EstoqueInicialResumoDto
        {
            DataReferencia = dto.DataReferencia,
            Unidade = dto.Unidade.Trim().ToUpperInvariant(),
            TotalLojas = resultados.Count,
            TotalItens = resultados.Sum(r => r.TotalItens),
            TotalUnidades = resultados.Sum(r => r.TotalUnidades),
            ResumoDeUpload = true,
            EnviadoEm = agora,
            Lojas = resultados
        };
    }

    public async Task<IReadOnlyList<EstoqueInicialResumoDto>> ListarAsync(Guid auditorId, CancellationToken ct)
    {
        var dados = await _db.EstoquesIniciais.AsNoTracking().Include(e => e.Itens)
            .Join(_db.Lojas.AsNoTracking(), e => e.LojaId, l => l.LojaId, (e, l) => new { e, l })
            .Where(x => (x.l.AuditorUsuarioId == auditorId || x.l.GerenteUsuarioId == auditorId))
            .OrderByDescending(x => x.e.DataReferencia).ThenBy(x => x.l.RazaoSocial).ToListAsync(ct);
        return dados.Select(x => new EstoqueInicialResumoDto
        {
            DataReferencia = x.e.DataReferencia, Unidade = x.e.Unidade, TotalLojas = 1,
            TotalItens = x.e.TotalItens, TotalUnidades = x.e.Itens.Sum(i => i.Quantidade),
            EnviadoEm = x.e.EnviadoEm,
            Lojas = new[] { new EstoqueInicialLojaResumoDto
            {
                LojaId = x.l.LojaId, Loja = x.l.RazaoSocial, TotalItens = x.e.TotalItens,
                TotalUnidades = x.e.Itens.Sum(i => i.Quantidade)
            }}
        }).ToList();
    }

    private static void ValidarEstrutura(EstoqueInicialDto dto)
    {
        if (dto.DataReferencia == default) throw new DomainException("data_referencia é obrigatória (AAAA-MM-DD).");
        if (string.IsNullOrWhiteSpace(dto.Unidade) || dto.Unidade.Trim().Length > 6) throw new DomainException("unidade é obrigatória e deve ter até 6 caracteres.");
        if (dto.Lojas is null || dto.Lojas.Count == 0) throw new DomainException("O arquivo não contém lojas.");
        if (dto.Lojas.Count > MaximoLojas) throw new DomainException($"O arquivo excede {MaximoLojas} lojas.");
    }

    private static async Task<byte[]> LerLimitadoAsync(Stream arquivo, CancellationToken ct)
    {
        using var memoria = new MemoryStream();
        var buffer = new byte[81_920];
        int lidos;
        while ((lidos = await arquivo.ReadAsync(buffer, ct)) > 0)
        {
            if (memoria.Length + lidos > TamanhoMaximoBytes) throw new DomainException("O arquivo de estoque inicial excede 20 MB.");
            memoria.Write(buffer, 0, lidos);
        }
        if (memoria.Length == 0) throw new DomainException("O arquivo de estoque inicial está vazio.");
        return memoria.ToArray();
    }
}
