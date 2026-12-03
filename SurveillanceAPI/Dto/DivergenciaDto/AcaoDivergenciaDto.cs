using System.ComponentModel.DataAnnotations;

namespace SurveillanceAPI.Dto.DivergenciaDto;

// Corpo de "resolver" e "justificar": a observação fica no histórico de auditoria da divergência.
public class AcaoDivergenciaDto
{
    [Required(ErrorMessage = "A observação é obrigatória.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "A observação deve ter entre 5 e 1000 caracteres.")]
    public string Observacao { get; init; } = null!;
}
