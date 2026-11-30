using System.ComponentModel.DataAnnotations;

namespace SurveillanceAPI.Dto.LojaDto;

public class DefinirMetaLojaDto
{
    [Range (0, 1_000_000, ErrorMessage = "Meta mensal invalida")]
    public int? MetaMensalNotas { get; init; }
}