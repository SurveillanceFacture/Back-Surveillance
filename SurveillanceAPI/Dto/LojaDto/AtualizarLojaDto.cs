using System.ComponentModel.DataAnnotations;

namespace SurveillanceAPI.Dto.LojaDto;

public class AtualizarLojaDto
{
    [Required(ErrorMessage = "A razão social é obrigatória.")]
    [StringLength(180)]
    public string RazaoSocial { get; init; } = null!;

    [Required(ErrorMessage = "O auditor é obrigatório.")]
    public Guid? AuditorUsuarioId { get; init; }

    [Required(ErrorMessage = "O gerente é obrigatório.")]
    public Guid? GerenteUsuarioId { get; init; }

    [StringLength(100)]
    public string? Rede { get; init; }

    [StringLength(100)]
    public string? Cidade { get; init; }

    [StringLength(2)]
    public string? Uf { get; init; }

    // Código da loja no ERP (ex.: "L01"). Na atualização, nulo = não altera; texto vazio = remove.
    [StringLength(20)]
    public string? CodigoErp { get; init; }
}