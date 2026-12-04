namespace SurveillanceAPI.Dto.UsuarioDto;

public class LerUsuarioDto
{
    public Guid UsuarioId { get; init; }
    public string NomeUsuario { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public int TipoUsuarioId { get; init; }
    public string TipoUsuario { get; init; } = string.Empty;
    public bool Status { get; init; }
    public DateTime? DataCriacao { get; init; }
    public DateTime? UltimoAcesso {get; init; }
    public string? FotoUrl { get; init; }

    // Coluna "Empresa" da lista de representantes.
    // Auditor: todas as lojas ativas pelas quais é responsável. Gerente: no máximo uma. Administrador: vazio.
    public IReadOnlyList<LojaVinculadaDto> Lojas { get; set; } = [];
}

public class LojaVinculadaDto
{
    public Guid LojaId { get; init; }
    public string RazaoSocial { get; init; } = null!;
    public string Cnpj { get; init; } = null!;
}