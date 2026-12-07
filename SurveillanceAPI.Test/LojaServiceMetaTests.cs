using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Interface;
using Xunit;

namespace SurveillanceAPI.Test;

public class LojaServiceMetaTests
{
    private static readonly Guid GerenteDaLoja = Guid.NewGuid();

    private static Loja NovaLoja() =>
        new("Loja Teste", "11222333000181", Guid.NewGuid(), GerenteDaLoja, Guid.NewGuid());

    // Só o que DefinirMetaAsync usa; o resto falha alto se alguém chamar.
    private sealed class RepositorioFalso : ILojaRepository
    {
        private readonly Loja? _loja;
        public int Salvamentos { get; private set; }

        public RepositorioFalso(Loja? loja) => _loja = loja;

        public Task<Loja?> ObterPorIdAsync(Guid id, CancellationToken ct) => Task.FromResult(_loja);
        public Task SalvarAsync(CancellationToken ct) { Salvamentos++; return Task.CompletedTask; }

        public Task<bool> CnpjExisteAsync(string cnpj, Guid? ignorarLojaId, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> CodigoErpEmUsoAsync(Guid auditorId, string codigo, Guid? ignorarLojaId, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> GerenteVinculadoAsync(Guid gerenteId, Guid? ignorarLojaId, CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<Loja> Itens, int Total)> ListarAsync(string? busca, bool? ativo, string? rede, Guid? auditorId, Guid? gerenteId, int pagina, int tamanho, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Usuario>> ListarGerentesDisponiveisAsync(string? busca, Guid? lojaAtualId, int limite, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> UsuarioVinculadoAsync(Guid usuarioId, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Loja>> ListarAtivasPorUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds, CancellationToken ct) => throw new NotImplementedException();
        public void Adicionar(Loja loja) => throw new NotImplementedException();
    }

    private static LojaService Servico(RepositorioFalso repo) => new(repo, null!);

    [Fact]
    public async Task Gerente_da_loja_define_a_meta_e_ela_e_salva()
    {
        var loja = NovaLoja();
        var repo = new RepositorioFalso(loja);

        var resultado = await Servico(repo).DefinirMetaAsync(loja.LojaId, 1600, GerenteDaLoja, CancellationToken.None);

        Assert.Equal(1600, resultado.MetaMensalNotas);
        Assert.Equal(1600, loja.MetaMensalNotas);
        Assert.Equal(1, repo.Salvamentos);
    }

    [Fact]
    public async Task Gerente_pode_remover_a_meta_enviando_nulo()
    {
        var loja = NovaLoja();
        loja.DefinirMeta(1000);

        var resultado = await Servico(new RepositorioFalso(loja))
            .DefinirMetaAsync(loja.LojaId, null, GerenteDaLoja, CancellationToken.None);

        Assert.Null(resultado.MetaMensalNotas);
    }

    [Fact]
    public async Task Gerente_de_outra_loja_recebe_nao_encontrada_e_nada_e_salvo()
    {
        var loja = NovaLoja();
        var repo = new RepositorioFalso(loja);

        await Assert.ThrowsAsync<DomainException.NaoEncontradoException>(() =>
            Servico(repo).DefinirMetaAsync(loja.LojaId, 500, Guid.NewGuid(), CancellationToken.None));

        Assert.Null(loja.MetaMensalNotas);
        Assert.Equal(0, repo.Salvamentos);
    }

    [Fact]
    public async Task Loja_inexistente_recebe_nao_encontrada()
    {
        await Assert.ThrowsAsync<DomainException.NaoEncontradoException>(() =>
            Servico(new RepositorioFalso(null)).DefinirMetaAsync(Guid.NewGuid(), 500, GerenteDaLoja, CancellationToken.None));
    }

    [Fact]
    public async Task Loja_desativada_nao_aceita_meta()
    {
        var loja = NovaLoja();
        loja.Desativar();

        await Assert.ThrowsAsync<DomainException>(() =>
            Servico(new RepositorioFalso(loja)).DefinirMetaAsync(loja.LojaId, 500, GerenteDaLoja, CancellationToken.None));
    }
}