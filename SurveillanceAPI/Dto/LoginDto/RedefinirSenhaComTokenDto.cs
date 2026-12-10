using System.ComponentModel.DataAnnotations;

namespace SurveillanceAPI.Dto;

public class RedefinirSenhaComTokenDto
{
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(254)]
    public string Email { get; init; } = null!;

    [Required(ErrorMessage = "O código é obrigatório.")]
    [StringLength(16)]
    public string Codigo { get; init; } = null!;

    [Required(ErrorMessage = "A nova senha é obrigatória.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 128 caracteres.")]
    public string NovaSenha { get; init; } = null!;
}