using System.Text.RegularExpressions;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.XML;

namespace SurveillanceAPI.Applications.Correcao;

public sealed record ErpLocalizador(string IdLancamento, int IndiceItem);

public sealed record DivergenciaAnalisada(
    DivergenciasDto Divergencia,
    ErpLocalizador? Alvo,
    AlteracaoErp? Alteracao,
    string? MotivoSemCorrecao);

public sealed record PlanoItem(
    ErpLocalizador Alvo,
    int NumeroItem,
    string? Ean,
    IReadOnlyList<AlteracaoErp> Alteracoes);

public sealed record AnaliseDocumento(
    IReadOnlyList<DivergenciaAnalisada> Divergencias,
    IReadOnlyList<PlanoItem> Planos);

// Frases fixas escritas em código (nunca vêm do XML), por isso podem ir à IA sem risco de injeção.
public static class MotivosSemCorrecao
{
    public const string NcmDoCadastro = "o NCM do ERP vem do cadastro de produtos; o ajuste deve ser feito no cadastro do produto, não no lançamento";
    public const string ItemSomenteNoErp = "o item consta no ERP e não na nota; a conferência ou remoção deve ser feita manualmente no ERP";
    public const string ItemAusente = "o item precisa ser lançado manualmente no ERP";
    public const string EanRepetido = "o EAN se repete na nota ou no ERP e a correção automática poderia atingir o item errado";
    public const string SemLocalizador = "o lançamento do ERP não tem identificador único no arquivo";
    public const string NcmInvalido = "o NCM da nota não tem 8 dígitos";
    public const string ValorInvalido = "o valor da nota é zero ou negativo";
    public const string TotalNaoConfere = "o valor total da nota não confere com quantidade × valor unitário";
    public const string SemRegra = "não há regra de correção automática para este campo";
    public const string SemGtin = "o item não tem EAN (GTIN) válido e não dá para localizá-lo com segurança no ERP";
}

// Chave de acesso de DF-e: 44 posições. Desde 01/07/2026 (NT 2026.004) o trecho do CNPJ do emitente
// pode ter letras, então a chave NÃO é mais um número: [0-9]{6}[A-Z0-9]{12}[0-9]{26}.
public static class ChaveDfe
{
    private static readonly Regex Formato =
        new("^[0-9]{6}[A-Z0-9]{12}[0-9]{26}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Mantém só dígitos e letras A-Z (maiúsculas): tira espaços e pontuação do DANFE e padroniza a caixa.
    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return string.Empty;

        var buffer = new char[valor.Length];
        var n = 0;
        foreach (var c in valor)
        {
            if (c is >= '0' and <= '9' or >= 'A' and <= 'Z') buffer[n++] = c;
            else if (c is >= 'a' and <= 'z') buffer[n++] = char.ToUpperInvariant(c);
        }

        return new string(buffer, 0, n);
    }

    public static bool Valida(string normalizada) => Formato.IsMatch(normalizada);

    // Dígito verificador (módulo 11, pesos 2..9 da direita para a esquerda sobre os 43 primeiros caracteres).
    // Letras valem (código ASCII - 48), regra do CNPJ alfanumérico. Chave com DV errado não é uma chave real.
    public static bool DvConfere(string normalizada)
    {
        if (!Valida(normalizada)) return false;

        var soma = 0;
        var peso = 2;
        for (var i = 42; i >= 0; i--)
        {
            soma += (normalizada[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }

        var resto = soma % 11;
        var dv = resto < 2 ? 0 : 11 - resto;
        return normalizada[43] - '0' == dv;
    }
}

public static class Digitos
{
    public static string Somente(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return string.Empty;

        var buffer = new char[valor.Length];
        var n = 0;
        foreach (var c in valor)
            if (c is >= '0' and <= '9') buffer[n++] = c;

        return new string(buffer, 0, n);
    }
}

public static class GravidadeParser
{
    public static GravidadeDivergencia Converter(string? gravidade) =>
        gravidade?.Trim().ToLowerInvariant() switch
        {
            "critica" or "crítica" => GravidadeDivergencia.Critica,
            "alta" => GravidadeDivergencia.Alta,
            "baixa" => GravidadeDivergencia.Baixa,
            _ => GravidadeDivergencia.Media
        };
}
