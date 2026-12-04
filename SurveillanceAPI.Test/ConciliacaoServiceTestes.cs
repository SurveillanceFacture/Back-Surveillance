using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Core.Engine;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;
using SurveillanceAPI.Dto.ApiUpload.Conciliacao;
using SurveillanceAPI.Dto.ApiUpload.ERP;
using SurveillanceAPI.Dto.ApiUpload.XML;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Interface;
using SurveillanceAPI.Interfaces;
using SurveillanceAPI.Services.Impacto;
using Xunit;

namespace SurveillanceAPI.Test.Applications;

public class ConciliacaoServiceTestes
{
    private sealed class FakeConciliacaoRepository : IConciliacaoRepository
    {
        public Comparacao? ComparacaoArmazenada { get; set; }
        public bool SalvarChamado { get; private set; }
        public int QuantidadeDivergenciasNoMomentoDoSave { get; private set; }

        public Task<Comparacao?> ObterComparacaoComDivergenciasAsync(long comparacaoId, CancellationToken ct) =>
            Task.FromResult(ComparacaoArmazenada?.ComparacaoId == comparacaoId ? ComparacaoArmazenada : null);

        public Task<IReadOnlyList<Divergencia>> ListarDivergenciasPorComparacaoAsync(long comparacaoId, CancellationToken ct)
        {
            IReadOnlyList<Divergencia> lista = ComparacaoArmazenada?.Divergencias
                .OrderByDescending(d => d.ImpactoFinanceiro)
                .ToList() ?? [];
            return Task.FromResult(lista);
        }

        public Task SalvarAsync(CancellationToken ct)
        {
            SalvarChamado = true;
            QuantidadeDivergenciasNoMomentoDoSave = ComparacaoArmazenada?.Divergencias.Count ?? 0;
            return Task.CompletedTask;
        }
    }

    private static ConciliacaoEngine CriarEngineReal()
    {
        var calculadora = new CalculadoraImpactoService();
        return new ConciliacaoEngine(Array.Empty<IConciliacaoRegra>(), calculadora);
    }

    [Fact]
    public async Task ConciliarEPersistirAsync_DevePersistirTodasDivergenciasAntesDeAplicarLimite()
    {
        // Arrange
        var comparacao = new Comparacao(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "35260100000000000000550010000000011000000010",
            "hash-xml-teste");

        var repo = new FakeConciliacaoRepository { ComparacaoArmazenada = comparacao };
        var service = new ConciliacaoService(CriarEngineReal(), repo);

        var request = new ConciliacaoRequestDto
        {
            ItensXml =
            [
                new ItemNotaFiscalDto { NumeroItem = 1, CodigoProduto = "P1", Ean = "7890000000011", Descricao = "Item 1", Quantidade = 2, ValorUnitario = 10m, ValorTotal = 20m },
                new ItemNotaFiscalDto { NumeroItem = 2, CodigoProduto = "P2", Ean = "7890000000022", Descricao = "Item 2", Quantidade = 5, ValorUnitario = 50m, ValorTotal = 250m }
            ],
            ItensErp = [] // Ambos ausentes no ERP -> gera 2 divergências
        };

        // Act (limite = 1, mas 2 divergências devem ser salvas no banco)
        var resultado = await service.ConciliarEPersistirAsync(comparacao.ComparacaoId, request, limite: 1, CancellationToken.None);

        // Assert
        Assert.True(repo.SalvarChamado);
        Assert.Equal(2, repo.QuantidadeDivergenciasNoMomentoDoSave);
        Assert.Equal(2, comparacao.Divergencias.Count);
        Assert.Equal(StatusComparacao.ComDivergencias, comparacao.Status);
        Assert.Single(resultado);
        Assert.Equal("7890000000022", resultado[0].Ean); // Maior impacto financeiro vem primeiro
    }

    [Fact]
    public async Task ConciliarEPersistirAsync_ComparacaoInexistente_DeveLancarDomainException()
    {
        var repo = new FakeConciliacaoRepository { ComparacaoArmazenada = null };
        var service = new ConciliacaoService(CriarEngineReal(), repo);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.ConciliarEPersistirAsync(999, new ConciliacaoRequestDto(), 10, CancellationToken.None));
    }

    [Fact]
    public async Task ListarDivergenciasAsync_DeveRetornarDivergenciasPersistidasMapeadas()
    {
        var comparacao = new Comparacao(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "35260100000000000000550010000000011000000010",
            "hash-xml-teste");

        comparacao.AdicionarDivergencia(
            "DivergenciaPreco", "ValorUnitario", "10.00", "15.00", 50.00m,
            GravidadeDivergencia.Alta, 1, "P1", "7890000000011");

        var repo = new FakeConciliacaoRepository { ComparacaoArmazenada = comparacao };
        var service = new ConciliacaoService(CriarEngineReal(), repo);

        var lista = await service.ListarDivergenciasAsync(comparacao.ComparacaoId, CancellationToken.None);

        Assert.Single(lista);
        Assert.Equal(50.00m, lista[0].ImpactoFinanceiro);
        Assert.Equal("Alta", lista[0].Gravidade);
        Assert.Equal("7890000000011", lista[0].Ean);
    }
}