using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Services.Impacto;

namespace SurveillanceAPI.Test
{
    public class CalculadoraImpactoServiceTestes
    {
        private readonly CalculadoraImpactoService _service = new();

        [Fact]
        public void CalcularImpactos_QuandoItemNaoLancadoNoErp_DeveCalcularTotalDoXml()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", TipoDivergencia = "ItemNaoLancadoNoErp" }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 10, ValorUnitario = 15.50m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, []);

            Assert.Equal(155.00m, resultado[0].ImpactoFinanceiro);
        }

        [Fact]
        public void CalcularImpactos_QuandoItemSemNotaFiscal_DeveCalcularTotalDoErp()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", TipoDivergencia = "ItemSemNotaFiscal" }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 4, ValorUnitario = 25.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, [], itensErp);

            Assert.Equal(100.00m, resultado[0].ImpactoFinanceiro);
        }

        [Fact]
        public void CalcularImpactos_QuandoDivergenciaDeValorUnitario_DeveCalcularDiferencaVezesQuantidadeXml()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", CampoComparado = "ValorUnitario" }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 5, ValorUnitario = 10.00m }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 5, ValorUnitario = 12.50m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, itensErp);

            Assert.Equal(12.50m, resultado[0].ImpactoFinanceiro);
        }

        [Fact]
        public void CalcularImpactos_QuandoDivergenciaDeQuantidade_DeveCalcularDiferencaVezesValorUnitarioXml()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", CampoComparado = "Quantidade" }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 12, ValorUnitario = 5.00m }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 1, ValorUnitario = 5.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, itensErp);

            Assert.Equal(55.00m, resultado[0].ImpactoFinanceiro);
        }

        [Theory]
        [InlineData("NCM")]
        [InlineData("CFOP")]
        public void CalcularImpactos_QuandoDivergenciaFiscal_DeveRetornarValorTotalDaOperacao(string campo)
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", CampoComparado = campo }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 3, ValorUnitario = 40.00m }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 3, ValorUnitario = 40.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, itensErp);

            Assert.Equal(120.00m, resultado[0].ImpactoFinanceiro);
        }

        [Theory]
        [InlineData("Unidade")]
        [InlineData("CodigoProduto")]
        public void CalcularImpactos_QuandoDivergenciaCadastral_DeveRetornarZero(string campo)
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", CampoComparado = campo }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 10, ValorUnitario = 50.00m }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 10, ValorUnitario = 50.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, itensErp);

            Assert.Equal(0m, resultado[0].ImpactoFinanceiro);
        }

        [Fact]
        public void CalcularImpactos_QuandoResultadoTiverTerceiraCasaCinco_DeveAplicarArredondamentoComercial()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = "7891000100103", CampoComparado = "ValorUnitario" }
            };
            var itensXml = new List<ItemNotaFiscalDto>
            {
                new() { Ean = "7891000100103", Quantidade = 3, ValorUnitario = 10.335m }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 3, ValorUnitario = 10.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, itensXml, itensErp);

            Assert.Equal(1.01m, resultado[0].ImpactoFinanceiro);
        }

        [Fact]
        public void CalcularImpactos_QuandoEanTiverEspacosOuItemNaoExistir_DeveTratarCorretamente()
        {
            var divergencias = new List<DivergenciasDto>
            {
                new() { Ean = " 7891000100103 ", TipoDivergencia = "ItemSemNotaFiscal" },
                new() { Ean = "9999999999999", CampoComparado = "ValorUnitario" }
            };
            var itensErp = new List<ItemMovimentacaoErpDto>
            {
                new() { Ean = "7891000100103", Quantidade = 2, ValorUnitario = 30.00m }
            };

            var resultado = _service.CalcularImpactos(divergencias, [], itensErp);

            Assert.Equal(60.00m, resultado[0].ImpactoFinanceiro);
            Assert.Equal(0m, resultado[1].ImpactoFinanceiro);
        }
    }
}