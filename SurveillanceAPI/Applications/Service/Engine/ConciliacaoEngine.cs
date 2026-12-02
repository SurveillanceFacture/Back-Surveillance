using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography.X509Certificates;

namespace SurveillanceAPI.Services.Engine
{
    public class ConciliacaoEngine
    {
        public const string TipoItemSomenteNoErp = "ItemSomenteNoErp";
        public const string CampoItemSomenteNoErp = "ItemNoErp";

        private readonly IEnumerable<IConciliacaoRegra> _regras;

        public ConciliacaoEngine(IEnumerable<IConciliacaoRegra> regras)
        {
            _regras = regras;
        }

        public List<DivergenciasDto> Conciliar(Guid id, List<ItemNotaFiscalDto> itensXML, List<ItemMovimentacaoErpDto> itensERP)
        {
            var Divergencias = new List<DivergenciasDto>();
            
            var usados = new bool[itensERP.Count];

            foreach (var itemXml in itensXML)
            {
                var itemErp = LocalizarNaoUsado(itensERP, usados, itemXml.Ean);

                if (itemErp == null)
                {
                    Divergencias.Add(new DivergenciasDto
                    {
                        ComparacaoId = id,
                        NumeroItem = itemXml.NumeroItem,
                        CodigoProduto = itemXml.CodigoProduto,
                        Ean = itemXml.Ean,
                        TipoDivergencia = "ItemNaoLancadoNoErp",
                        CampoComparado = "NumeroItem",
                        ValorXML = $"Presente em (Ean{itemXml.Ean})",
                        ValorERP = "Não Encontrado",
                        Gravidade = nameof(GravidadeDivergencia.Alta),
                        Descricao = $"O Item '{itemXml.Descricao}' (Ean:{itemXml.Ean}) consta na nota fiscal, mas não foi lancada no Erp.",
                        AcaoRecomendada = "Dar entrada manual no item no sistema Erp."

                    });
                    continue;
                }


                foreach (var regra in _regras)
                {
                    var divergencia = regra.Validar(id, itemXml, itemErp);

                    if (divergencia != null)
                    {
                        Divergencias.Add(divergencia);

                    }




                }
            }
            // Itens do ERP que ninguém da nota reivindicou: existem no lançamento mas não na nota.
            for (var i = 0; i < itensERP.Count; i++)
            {
                if (usados[i]) continue;
                var itemErp = itensERP[i];
                Divergencias.Add(new DivergenciasDto
                {
                    ComparacaoId = id,
                    NumeroItem = null,
                    CodigoProduto = itemErp.CodigoProduto,
                    Ean = itemErp.Ean,
                    TipoDivergencia = TipoItemSomenteNoErp,
                    CampoComparado = CampoItemSomenteNoErp,
                    ValorXML = "Não consta na nota",
                    ValorERP = $"Presente em (Ean{itemErp.Ean})",
                    Gravidade = nameof(GravidadeDivergencia.Alta),
                    Descricao = $"O item (Ean:{itemErp.Ean}) foi lançado no Erp, mas não consta na nota fiscal.",
                    AcaoRecomendada = "Conferir o lançamento no Erp: o item pode ter sido lançado indevidamente ou a nota está incompleta."
                });
            }

            return Divergencias;
        }

        private static ItemMovimentacaoErpDto? LocalizarNaoUsado(List<ItemMovimentacaoErpDto> itensERP, bool[] usados, string? ean)
        {
            var chave = (ean ?? string.Empty).Trim();
            if (chave.Length == 0) return null; 

            for (var i = 0; i < itensERP.Count; i++)
            {
                if (usados[i]) continue;
                if (!string.Equals((itensERP[i].Ean ?? string.Empty).Trim(), chave, StringComparison.Ordinal)) continue;
                usados[i] = true;
                return itensERP[i];
            }
            return null;
        }
    }
}

