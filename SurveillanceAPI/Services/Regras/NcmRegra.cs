using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;

namespace SurveillanceAPI.Services.Regras
{
    public class NcmRegra: IConciliacaoRegra
    {
        public string NomeCampo => "NCM";

        public DivergenciasDto? Validar(long comparacaoId, ItemNotaFiscalDto ItemXML, ItemMovimentacaoErpDto ItemERP)
        {
            if(ItemXML.NCM != ItemERP.NCM)
            {
                return new DivergenciasDto
                {
                    NumeroItem = ItemXML.NumeroItem,
                    CampoComparado = NomeCampo,
                    Ean = ItemXML.Ean,
                    ValorXML = ItemXML.NCM,
                    ValorERP = ItemERP.NCM,
                    Gravidade = "Critica",
                    DataDeteccao = DateTimeOffset.UtcNow
                };
            }

            return null;
        }

    }
}