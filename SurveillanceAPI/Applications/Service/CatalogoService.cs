using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.CatalogoDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Infraestructure.Persistence;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Catalogo;

public class CatalogoService
{
    public const int TamanhoMaximoBytes = 5_000_000;
    private const int MaximoProdutos = 20_000;
    private const int MaximoErrosListados = 10;
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);
    private readonly AppDbContext _db;
    private readonly ICatalogoRepository _catalogo;

    public CatalogoService(AppDbContext db, ICatalogoRepository catalogo)
    {
        _db = db;
        _catalogo = catalogo;
    }

    public async Task<ResumoCatalogoDto> SubstituirAsync(Guid auditorId, Guid lojaId, Stream arquivo, CancellationToken ct)
    {
        await ValidarAcessoLojaAsync(auditorId, lojaId, ct);
        var bytes = await LerLimitadoAsync(arquivo, ct);
        var produtos = Desserializar(bytes);
        var entidades = Validar(lojaId, produtos, DateTime.UtcNow);
        await _catalogo.SubstituirAsync(lojaId, entidades, ct);
        return Resumir(entidades);
    }

    public async Task<ResumoCatalogoDto> ObterResumoAsync(Guid auditorId, Guid lojaId, CancellationToken ct)
    {
        await ValidarAcessoLojaAsync(auditorId, lojaId, ct);
        return Resumir(await _catalogo.ListarAsync(lojaId, ct));
    }

    public async Task<IReadOnlyList<ProdutoCatalogo>> ObterProdutosAsync(Guid auditorId, Guid lojaId, CancellationToken ct)
    {
        await ValidarAcessoLojaAsync(auditorId, lojaId, ct);
        return (await _catalogo.ListarAsync(lojaId, ct))
            .Select(p => new ProdutoCatalogo(p.Codigo, p.Ean, p.Ncm, p.UnidadeEstoque, p.UnidadeCompra, p.Fator))
            .ToList();
    }

    private async Task ValidarAcessoLojaAsync(Guid auditorId, Guid lojaId, CancellationToken ct)
    {
        var existe = await _db.Lojas.AsNoTracking().AnyAsync(
            l => l.LojaId == lojaId && (l.AuditorUsuarioId == auditorId || l.GerenteUsuarioId == auditorId) && l.StatusLoja, ct);
        if (!existe) throw new DomainException("Loja não encontrada ou sem acesso.");
    }

    private static async Task<byte[]> LerLimitadoAsync(Stream arquivo, CancellationToken ct)
    {
        using var memoria = new MemoryStream();
        var buffer = new byte[81_920];
        int lidos;
        while ((lidos = await arquivo.ReadAsync(buffer, ct)) > 0)
        {
            if (memoria.Length + lidos > TamanhoMaximoBytes)
                throw new DomainException("O arquivo do catálogo excede 5 MB.");
            memoria.Write(buffer, 0, lidos);
        }
        var bytes = memoria.ToArray();
        return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
            ? bytes[3..] : bytes;
    }

    private static List<ProdutoErpDto?> Desserializar(byte[] bytes)
    {
        try
        {
            return JsonSerializer.Deserialize<List<ProdutoErpDto?>>(bytes, Opcoes)
                   ?? throw new DomainException("O arquivo do catálogo está vazio.");
        }
        catch (JsonException)
        {
            throw new DomainException("Catálogo inválido. Esperada uma lista JSON de produtos.");
        }
    }

    private static List<CatalogoProduto> Validar(Guid lojaId, List<ProdutoErpDto?> produtos, DateTime agora)
    {
        if (produtos.Count == 0) throw new DomainException("O catálogo não tem nenhum produto.");
        if (produtos.Count > MaximoProdutos) throw new DomainException($"O catálogo excede {MaximoProdutos} produtos.");

        var erros = new List<string>();
        var entidades = new List<CatalogoProduto>(produtos.Count);
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < produtos.Count; i++)
        {
            var p = produtos[i];
            var pos = i + 1;
            if (p is null) { erros.Add($"Produto {pos}: vazio."); continue; }

            var codigo = (p.Codigo ?? string.Empty).Trim();
            var ean = (p.Ean ?? string.Empty).Trim();
            var descricao = (p.Descricao ?? string.Empty).Trim();
            var ncm = (p.Ncm ?? string.Empty).Trim();
            var estoque = (p.unidadeEstoque ?? string.Empty).Trim().ToUpperInvariant();
            var compra = (p.embalagemCompra?.Unidade ?? string.Empty).Trim().ToUpperInvariant();
            var fator = p.embalagemCompra?.Fator ?? 0m;
            var categoria = (p.Categoria ?? string.Empty).Trim();
            var rotulo = $"Produto {pos} ({codigo})";
            var errosAntes = erros.Count;

            if (codigo.Length is 0 or > 30) erros.Add($"{rotulo}: código vazio ou longo demais.");
            else if (!codigos.Add(codigo)) erros.Add($"{rotulo}: código repetido no arquivo.");
            if (ean.Length > 0 && (ean.Length is < 8 or > 14 || !ean.All(char.IsAsciiDigit))) erros.Add($"{rotulo}: EAN inválido.");
            if (descricao.Length > 300) erros.Add($"{rotulo}: descrição muito longa.");
            if (ncm.Length > 0 && (ncm.Length != 8 || !ncm.All(char.IsAsciiDigit))) erros.Add($"{rotulo}: NCM inválido.");
            if (estoque.Length is 0 or > 6) erros.Add($"{rotulo}: unidade de estoque inválida.");
            if (compra.Length > 6) erros.Add($"{rotulo}: unidade de compra muito longa.");
            else if (compra.Length > 0 && (fator <= 0 || fator > 100_000)) erros.Add($"{rotulo}: fator de compra inválido.");
            if (p.CustoReferencia < 0 || p.CustoReferencia > 1_000_000) erros.Add($"{rotulo}: custo inválido.");
            if (p.PrecoVenda < 0 || p.PrecoVenda > 1_000_000) erros.Add($"{rotulo}: preço de venda inválido.");
            if (categoria.Length > 100) erros.Add($"{rotulo}: categoria muito longa.");

            if (erros.Count == errosAntes)
                entidades.Add(new CatalogoProduto(lojaId, codigo, ean, descricao, ncm, estoque, compra,
                    compra.Length > 0 ? fator : 0m, agora, p.CustoReferencia, p.PrecoVenda, categoria));
        }

        if (erros.Count > 0)
        {
            var mensagem = string.Join(" ", erros.Take(MaximoErrosListados));
            var restante = erros.Count > MaximoErrosListados ? $" (e mais {erros.Count - MaximoErrosListados} erros)" : "";
            throw new DomainException($"Catálogo recusado, nada foi salvo. {mensagem}{restante}");
        }
        return entidades;
    }

    private static ResumoCatalogoDto Resumir(IReadOnlyCollection<CatalogoProduto> produtos)
    {
        var comEan = produtos.Where(p => p.Ean.Length > 0).ToList();
        return new ResumoCatalogoDto
        {
            TotalProdutos = produtos.Count,
            SemEan = produtos.Count - comEan.Count,
            ProdutosSemCusto = produtos.Count(p => p.CustoReferencia <= 0),
            EansRepetidos = comEan.GroupBy(p => p.Ean).Count(g => g.Count() > 1),
            AtualizadoEm = produtos.Count == 0 ? null : produtos.Max(p => p.AtualizadoEm)
        };
    }
}
