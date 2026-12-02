using SurveillanceAPI.Domains;
using System.Globalization;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;

namespace SurveillanceAPI.Services.Regras
{
    public class QuantidadeRegra : IConciliacaoRegra
    {
        public string NomeCampo => "Quantidade";

        public DivergenciasDto? Validar(long comparacaoId, ItemNotaFiscalDto ItemXML, ItemMovimentacaoErpDto ItemERP)
        {
            if (ItemXML.Quantidade != ItemERP.Quantidade)
            {
                return new DivergenciasDto
                {
                    NumeroItem = ItemXML.NumeroItem,
                    CampoComparado = NomeCampo,
                    Ean = ItemXML.Ean,
                    ValorXML = ItemXML.Quantidade.ToString(CultureInfo.InvariantCulture),
                    ValorERP = ItemERP.Quantidade.ToString(CultureInfo.InvariantCulture),
                    Gravidade = nameof(GravidadeDivergencia.Critica),
                    DataDeteccao = DateTimeOffset.UtcNow
                };
            }
            return null;
        }
    }
}