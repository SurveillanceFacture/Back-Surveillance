using System.Globalization;
using System.Text.Json.Serialization;

namespace SurveillanceAPI.Applications.Transcricao;

public static class TiposFato
{
    public const string ValorDiferente = "ValorDiferente";
    public const string ItemAusenteNoErp = "ItemAusenteNoErp";
    public const string ItemSomenteNoErp = "ItemSomenteNoErp";
    public const string LancamentoDuplicado = "LancamentoDuplicado";
    public const string UnidadeNaoConvertida = "UnidadeNaoConvertida";
    public const string ChaveInvalida = "ChaveInvalida";
    public const string NotaSemLancamento = "NotaSemLancamento";
    public const string NotaNaoAutorizadaLancada = "NotaNaoAutorizadaLancada";
    public const string ProdutoNaoCadastrado = "ProdutoNaoCadastrado";
    public const string ProdutoErpNaoCadastrado = "ProdutoErpNaoCadastrado";
    public const string UnidadeSemFator = "UnidadeSemFator";
    public const string MovimentacaoIncompativel = "MovimentacaoIncompativel";
}


public sealed record FatoDivergencia
{
    public required string Ref { get; init; }
    public required string Tipo { get; init; }
    public required string Campo { get; init; }
    public required string Gravidade { get; init; }
    public int? NumeroItem { get; init; }
    public string? Ean { get; init; }
    public string? ValorXml { get; init; }
    public string? ValorErp { get; init; }
    public string? Diferenca { get; init; }
    public string? Sentido { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PropostaAlterarErp { get; init; }
    public string? TotalErpAtual { get; init; }
    public string? TotalErpProposto { get; init; }

    public string? SemCorrecao { get; init; }

    public IEnumerable<string?> ValoresPermitidos()
    {
        yield return NumeroItem?.ToString(CultureInfo.InvariantCulture);
        yield return Ean;
        yield return ValorXml;
        yield return ValorErp;
        yield return Diferenca;
        yield return TotalErpAtual;
        yield return TotalErpProposto;
    }
}