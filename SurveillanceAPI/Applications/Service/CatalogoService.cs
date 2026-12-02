using System.Text.Json;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.CatalogoDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Catalogo;

public class CatalogoService
{
    public const int TamanhoMaximoBytes = 5_000_000;
    private const int MaximoProdutos = 20_000;
    private const int MaximoErrosListados = 10;

    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    private readonly ICatalogoRepository _catalogo;

    public CatalogoService(ICatalogoRepository catalogo) => _catalogo = catalogo;

    public async Task<ResumoCatalogoDto> SubstituirAsync(Guid auditorId, Stream arquivo, CancellationToken ct)
    {
        var bytes = await LerLimitadoAsync(arquivo, ct);
        var produtos = Desserializar(bytes);

        var agora = DateTime.UtcNow;
        var entidades = Validar(auditorId, produtos, agora);

        await _catalogo.SubstituirAsync(auditorId, entidades, ct);
        return Resumir(entidades);
    }

    public async Task<ResumoCatalogoDto> ObterResumoAsync(Guid auditorId, CancellationToken ct) =>
        Resumir(await _catalogo.ListarAsync(auditorId, ct));

    // No formato que o NormalizadorErp consome.
    public async Task<IReadOnlyList<ProdutoCatalogo>> ObterProdutosAsync(Guid auditorId, CancellationToken ct) =>
        (await _catalogo.ListarAsync(auditorId, ct))
        .Select(p => new ProdutoCatalogo(
            p.Codigo, p.Ean, p.Ncm, p.UnidadeEstoque, p.UnidadeCompra, p.Fator))
        .ToList();

    // ---------------- leitura ----------------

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

        // Arquivos salvos pelo Windows costumam começar com BOM UTF-8.
        return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
            ? bytes[3..]
            : bytes;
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
            throw new DomainException(
                "O arquivo do catálogo não é válido: esperada uma lista JSON de produtos " +
                "(codigo, ean, descricao, ncm, unidade_estoque, embalagem_compra).");
        }
    }

    // ---------------- validação ----------------

    private static List<CatalogoProduto> Validar(Guid auditorId, List<ProdutoErpDto?> produtos, DateTime agora)
    {
        if (produtos.Count == 0)
            throw new DomainException("O catálogo não tem nenhum produto.");

        if (produtos.Count > MaximoProdutos)
            throw new DomainException($"O catálogo excede {MaximoProdutos} produtos.");

        var erros = new List<string>();
        var entidades = new List<CatalogoProduto>(produtos.Count);
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < produtos.Count; i++)
        {
            var p = produtos[i];
            var posicao = i + 1;

            if (p is null)
            {
                erros.Add($"Produto {posicao}: vazio.");
                continue;
            }

            var codigo = (p.Codigo ?? string.Empty).Trim();
            var ean = (p.Ean ?? string.Empty).Trim();
            var descricao = (p.Descricao ?? string.Empty).Trim();
            var ncm = (p.Ncm ?? string.Empty).Trim();
            var estoque = (p.unidadeEstoque ?? string.Empty).Trim().ToUpperInvariant();
            var compra = (p.embalagemCompra?.Unidade ?? string.Empty).Trim().ToUpperInvariant();
            var fator = p.embalagemCompra?.Fator ?? 0m;
            var rotulo = $"Produto {posicao} ({Seguro(codigo)})";

            if (codigo.Length is 0 or > 30) erros.Add($"{rotulo}: código vazio ou com mais de 30 caracteres.");
            else if (!codigos.Add(codigo)) erros.Add($"{rotulo}: código repetido no arquivo.");

            if (ean.Length > 0 && (ean.Length is < 8 or > 14 || !ean.All(char.IsAsciiDigit)))
                erros.Add($"{rotulo}: EAN deve ter de 8 a 14 dígitos.");

            if (descricao.Length > 300) erros.Add($"{rotulo}: descrição com mais de 300 caracteres.");

            if (ncm.Length > 0 && (ncm.Length != 8 || !ncm.All(char.IsAsciiDigit)))
                erros.Add($"{rotulo}: NCM deve ter 8 dígitos.");

            if (estoque.Length is 0 or > 6) erros.Add($"{rotulo}: unidade de estoque vazia ou com mais de 6 caracteres.");
            
            if (p.CustoReferencia < 0 || p.CustoReferencia > 1_000_000)
                erros.Add($"{rotulo}: custo de referência inválido.");
            
            if (compra.Length > 6) erros.Add($"{rotulo}: unidade de compra com mais de 6 caracteres.");
            else if (compra.Length > 0 && (fator <= 0 || fator > 100_000))
                erros.Add($"{rotulo}: fator da embalagem de compra deve ser maior que zero.");

            if (erros.Count == 0)
                entidades.Add(new CatalogoProduto(auditorId, codigo, ean, descricao, ncm, estoque, compra,
                    compra.Length > 0 ? fator : 0m, agora, p.CustoReferencia));
        }

        if (erros.Count > 0)
        {
            var mostrados = string.Join(" ", erros.Take(MaximoErrosListados));
            var resto = erros.Count > MaximoErrosListados ? $" (e mais {erros.Count - MaximoErrosListados} erros)" : "";
            throw new DomainException($"Catálogo recusado, nada foi salvo. {mostrados}{resto}");
        }

        return entidades;
    }

    private static string Seguro(string texto)
    {
        var curto = texto.Length > 30 ? texto[..30] : texto;
        return new string(curto.Select(c => char.IsControl(c) ? '?' : c).ToArray());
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
