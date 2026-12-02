using SurveillanceAPI.Applications.Transcricao;
using SurveillanceAPI.Dto.ApiUpload.XML;

namespace SurveillanceAPI.Applications.Upload;

// Dá nome estável ao tipo de cada divergência (para ranking) e a frase fixa "por que importa".
// As frases são escritas em código: nunca vêm do XML nem do ERP.
public static class ClassificacaoDivergencia
{
    public static string Tipo(DivergenciasDto d)
    {
        if (!string.IsNullOrWhiteSpace(d.TipoDivergencia) && d.TipoDivergencia != TiposFato.ValorDiferente)
            return d.TipoDivergencia;

        return d.CampoComparado switch
        {
            "Quantidade" => "QuantidadeDiferente",
            "ValorUnitario" => "ValorUnitarioDiferente",
            "NCM" => "NcmDiferente",
            _ => TiposFato.ValorDiferente
        };
    }

    public static string PorQueImporta(string tipo) => tipo switch
    {
        "QuantidadeDiferente" =>
            "Quantidade diferente entre a nota e o ERP distorce o estoque e o custo da mercadoria vendida.",
        "ValorUnitarioDiferente" =>
            "Preço diferente entre a nota e o ERP distorce o custo, o valor do estoque e o crédito de imposto.",
        "NcmDiferente" =>
            "NCM errado altera a tributação do produto e pode gerar autuação.",
        "ItemNaoLancadoNoErp" =>
            "Mercadoria documentada na nota sem registro no ERP: estoque e resultado ficam errados.",
        TiposFato.ItemSomenteNoErp =>
            "Item lançado sem nota fiscal que o sustente: risco de lançamento indevido ou fraude.",
        TiposFato.NotaSemLancamento =>
            "Nota sem lançamento: compra sem entrada no estoque ou venda sem receita contabilizada, com risco fiscal.",
        TiposFato.NotaNaoAutorizadaLancada =>
            "Nota cancelada ou denegada lançada no ERP: entrada ou receita que não existe e crédito de imposto indevido.",
        TiposFato.MovimentacaoIncompativel =>
            "O ERP registrou a nota com direção oposta à operação fiscal, podendo inverter o efeito sobre o estoque e o resultado.",
        TiposFato.LancamentoDuplicado =>
            "Lançamento duplicado dobra estoque, custo ou receita da mesma nota.",
        TiposFato.UnidadeNaoConvertida =>
            "Quantidade lançada em caixa em vez de unidades: o estoque fica subestimado e o custo unitário errado.",
        TiposFato.ChaveInvalida =>
            "Chave de acesso com dígito verificador inválido: o documento pode ser falso ou adulterado e não sustenta crédito de imposto.",
        TiposFato.ProdutoNaoCadastrado or TiposFato.ProdutoErpNaoCadastrado or TiposFato.UnidadeSemFator =>
            "Cadastro incompleto impede a conferência desta mercadoria.",
        _ => "Diferença entre a nota fiscal e o ERP que precisa ser conferida."
    };
}