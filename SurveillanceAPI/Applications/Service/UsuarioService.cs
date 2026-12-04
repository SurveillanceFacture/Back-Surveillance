using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto;
using SurveillanceAPI.Dto.UsuarioDto;
using SurveillanceAPI.Exceptions;
using SurveillanceAPI.Inteface;
using SurveillanceAPI.Interface;

namespace SurveillanceAPI.Applications.Service;

public class UsuarioService
{
    private readonly IUsuarioRepository _repository;
    private readonly IHashSenha _hasher;
    private readonly ILogger<UsuarioService> _logger;
    private readonly ILojaRepository _loja;
    private readonly ProcessadorFotoPerfil _processador;
    private static readonly TimeSpan ValidadeSenhaTemporaria = TimeSpan.FromHours(48);

    public UsuarioService(IUsuarioRepository repository, IHashSenha hasher, ILogger<UsuarioService> logger, ILojaRepository loja, ProcessadorFotoPerfil processador)
    {
        _repository = repository;
        _hasher = hasher;
        _logger = logger;
        _loja = loja;
        _processador = processador;
    }

    public async Task<LerUsuarioDto> CriarAsync(CriarUsuarioDto dto, CancellationToken ct)
    {
        ValidarTipo(dto.TipoUsuarioId);

        var email = Normalizar(dto.Email);
        if (await _repository.EmailExisteAsync(email, null, ct))
            throw new DomainException("E-mail já cadastrado.");
        
        var hash = _hasher.Hash(dto.Senha);
        var usuario = new Usuario(dto.NomeUsuario, email, hash, dto.TipoUsuarioId);
        usuario.DefinirSenhaTemporaria(hash, ValidadeSenhaTemporaria);
        
        _repository.Adicionar(usuario);
        await _repository.SalvarAsync(ct);

        return await ComLojasAsync(usuario, ct);
    }

    public async Task<PaginaDto<LerUsuarioDto>> ListarAsync(FiltroUsuarioDto filtro, CancellationToken ct)
    {
        var (itens, total) = await _repository.ListarAsync(
            filtro.Busca, filtro.TipoUsuarioId, filtro.Ativo, filtro.Pagina, filtro.Tamanho, ct);

        return new PaginaDto<LerUsuarioDto>
        {
            Itens = await MapearComLojasAsync(itens, ct),
            Pagina = filtro.Pagina,
            Tamanho = filtro.Tamanho,
            Total = total
        };
    }

    public async Task<LerUsuarioDto> ObterAsync(Guid id, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(id, ct);
        return await ComLojasAsync(usuario, ct);
    }

    public async Task<LerUsuarioDto> AtualizarAsync(
        Guid id, AtualizarUsuarioDto dto, Guid usuarioLogadoId, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(id, ct);

        ValidarTipo(dto.TipoUsuarioId);

        if (id == usuarioLogadoId && dto.TipoUsuarioId != usuario.TipoUsuarioId)
            throw new DomainException("Você não pode alterar o seu próprio tipo de usuário.");
        
        // E-mail não é mais alterado aqui: o único caminho é PUT /api/usuarios/{id}/email.
        // Se o front ainda mandar um e-mail diferente do atual, falha com mensagem clara
        // (em vez de ignorar em silêncio e parecer que salvou).
        if (!string.IsNullOrWhiteSpace(dto.Email) && Normalizar(dto.Email) != usuario.Email)
            throw new DomainException("Para trocar o e-mail use PUT /api/usuarios/{id}/email.");

        if (dto.TipoUsuarioId != usuario.TipoUsuarioId && await _loja.UsuarioVinculadoAsync(id, ct))
            throw new DomainException.ConflitoException("O usuário é responsável por uma loja ativa e não pode mudar de tipo.");
        
        usuario.AlterarNome(dto.NomeUsuario);
        usuario.AlterarTipoUsuario(dto.TipoUsuarioId);

        await _repository.SalvarAsync(ct);

        return await ComLojasAsync(usuario, ct);
    }

    public async Task<LerUsuarioDto> CorrigirEmailAsync(Guid id, CorrigirEmailDto dto, Guid adminId,
            CancellationToken ct)
        {
            var usuario = await ObterOuFalharAsync(id, ct);
            var email = Normalizar(dto.NovoEmail);

            if (email == usuario.Email)
                throw new DomainException("O novo e-mail é igual ao atual.");

            if (await _repository.EmailExisteAsync(email, id, ct))
                throw new DomainException("E-mail já cadastrado.");

            var anterior = usuario.Email;
            usuario.CorrigirEmail(email);          // lança erro se o usuário já acessou
            await _repository.SalvarAsync(ct);

            _logger.LogInformation("Admin {Admin} corrigiu o e-mail do usuário {Id} de {Antigo} para {Novo}.",
                adminId, id, anterior, email);

            return await ComLojasAsync(usuario, ct);
        }

    public async Task DesativarAsync(Guid id, Guid usuarioLogadoId, CancellationToken ct)
    {
        if (id == usuarioLogadoId)
            throw new DomainException("Você não pode desativar a si mesmo.");

        var usuario = await ObterOuFalharAsync(id, ct);
        if (await _loja.UsuarioVinculadoAsync(id, ct))
            throw new DomainException.ConflitoException("O usuário é responsável por uma loja ativa. Troque o responsável antes.");
        usuario.Desativar();
        await _repository.SalvarAsync(ct);
    }

    public async Task ReativarAsync(Guid id, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(id, ct);
        usuario.Ativar();
        await _repository.SalvarAsync(ct);
    }

    public async Task RedefinirSenhaAsync(Guid id, RedefinirSenhaDto dto, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(id, ct);
        usuario.DefinirSenhaTemporaria(_hasher.Hash(dto.NovaSenha), ValidadeSenhaTemporaria);
        await _repository.SalvarAsync(ct);
    }

    public async Task AlterarMinhaSenhaAsync(Guid usuarioLogadoId, AlterarSenhaDto dto, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(usuarioLogadoId, ct);

        if (!_hasher.Validar(usuario.HashSenha, dto.SenhaAtual))
            throw new DomainException("Senha atual incorreta.");

        if (dto.SenhaAtual == dto.NovaSenha)
            throw new DomainException("A nova senha deve ser diferente da atual.");

        usuario.AlterarSenha(_hasher.Hash(dto.NovaSenha));
        await _repository.SalvarAsync(ct);
    }


    // ---------- Autoatendimento: nome e e-mail do próprio usuário, sempre com a senha atual ----------

    public async Task<LerUsuarioDto> AlterarMeuNomeAsync(
        Guid usuarioLogadoId, AlterarMeuNomeDto dto, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(usuarioLogadoId, ct);
        ConferirSenhaAtual(usuario, dto.SenhaAtual);

        var novoNome = dto.NovoNome.Trim();
        if (novoNome == usuario.NomeUsuario)
            throw new DomainException("O novo nome é igual ao atual.");

        usuario.AlterarNome(novoNome);
        await _repository.SalvarAsync(ct);

        _logger.LogInformation("Usuário {Id} alterou o próprio nome.", usuarioLogadoId);

        return await ComLojasAsync(usuario, ct);
    }

    public async Task<LerUsuarioDto> AlterarMeuEmailAsync(
        Guid usuarioLogadoId, AlterarMeuEmailDto dto, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(usuarioLogadoId, ct);

        // A senha vem ANTES de qualquer checagem de e-mail: quem não sabe a senha não descobre
        // quais e-mails já estão cadastrados.
        ConferirSenhaAtual(usuario, dto.SenhaAtual);

        var email = Normalizar(dto.NovoEmail);

        if (email == usuario.Email)
            throw new DomainException("O novo e-mail é igual ao atual.");

        if (await _repository.EmailExisteAsync(email, usuarioLogadoId, ct))
            throw new DomainException("E-mail já cadastrado.");

        var anterior = usuario.Email;
        usuario.AlterarEmail(email);
        await _repository.SalvarAsync(ct);

        _logger.LogInformation("Usuário {Id} alterou o próprio e-mail de {Antigo} para {Novo}.",
            usuarioLogadoId, anterior, email);

        return await ComLojasAsync(usuario, ct);
    }

    private void ConferirSenhaAtual(Usuario usuario, string senhaAtual)
    {
        if (!_hasher.Validar(usuario.HashSenha, senhaAtual))
            throw new DomainException("Senha atual incorreta.");
    }

    private async Task<Usuario> ObterOuFalharAsync(Guid id, CancellationToken ct) =>
        await _repository.ObterPorIdAsync(id, ct)
        ?? throw new DomainException("Usuário não encontrado.");

    private static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    private static void ValidarTipo(int tipoUsuarioId)
    {
        if (!Enum.IsDefined((TipoUsuarioEnum)tipoUsuarioId))
            throw new DomainException("Tipo de usuário inválido.");
    }

    private async Task<LerUsuarioDto> ComLojasAsync(Usuario usuario, CancellationToken ct) =>
        (await MapearComLojasAsync([usuario], ct))[0];

    // Uma única consulta de lojas para todos os usuários da página.
    private async Task<List<LerUsuarioDto>> MapearComLojasAsync(
        IReadOnlyList<Usuario> usuarios, CancellationToken ct)
    {
        var dtos = usuarios.Select(Mapear).ToList();
        var lojas = await _loja.ListarAtivasPorUsuariosAsync(
            usuarios.Select(u => u.UsuarioId).ToList(), ct);

        foreach (var dto in dtos)
        {
            dto.Lojas = lojas
                .Where(l => l.AuditorUsuarioId == dto.UsuarioId || l.GerenteUsuarioId == dto.UsuarioId)
                .Select(l => new LojaVinculadaDto
                {
                    LojaId = l.LojaId,
                    RazaoSocial = l.RazaoSocial,
                    Cnpj = l.Cnpj
                })
                .ToList();
        }

        return dtos;
    }
    public async Task AlterarMinhaFotoAsync(Guid usuarioLogadoId, Stream arquivo, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(usuarioLogadoId, ct);
        var bytes = await _processador.ProcessarAsync(arquivo, ct);

        var existente = await _repository.ObterFotoAsync(usuarioLogadoId, ct);
        if (existente is null) _repository.AdicionarFoto(new UsuarioFoto(usuarioLogadoId, bytes));
        else existente.Substituir(bytes);

        usuario.MarcarFoto();
        await _repository.SalvarAsync(ct);
    }

    public async Task RemoverMinhaFotoAsync(Guid usuarioLogadoId, CancellationToken ct)
    {
        var usuario = await ObterOuFalharAsync(usuarioLogadoId, ct);
        var existente = await _repository.ObterFotoAsync(usuarioLogadoId, ct);
        if (existente is not null) _repository.RemoverFoto(existente);
        usuario.LimparFoto();
        await _repository.SalvarAsync(ct);
    }

    public Task<UsuarioFoto?> ObterFotoAsync(Guid id, CancellationToken ct) =>
        _repository.ObterFotoAsync(id, ct);

    private static LerUsuarioDto Mapear(Usuario u) => new()
    {
        UsuarioId = u.UsuarioId,
        NomeUsuario = u.NomeUsuario,
        Email = u.Email,
        TipoUsuarioId = u.TipoUsuarioId,
        TipoUsuario = u.TipoUsuario?.NomeTipoUsuario ?? ((TipoUsuarioEnum)u.TipoUsuarioId).ToString(),
        Status= u.StatusUsuario,
        DataCriacao = u.DataCriacao,
        UltimoAcesso = u.UltimoAcesso,
        FotoUrl = u.FotoAtualizadaEm is null ? null
            : $"/api/usuarios/{u.UsuarioId}/foto?v={u.FotoAtualizadaEm.Value.Ticks}"
    };
}
