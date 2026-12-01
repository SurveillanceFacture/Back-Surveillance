using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Catalogo;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.CatalogoDto;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/catalogo")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class CatalogoController : ControllerBase
{
    private readonly CatalogoService _service;

    public CatalogoController(CatalogoService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    /// <summary>Envia o produtos.json. Substitui por inteiro o catálogo anterior do auditor.</summary>
    [HttpPut]
    [EnableRateLimiting("conciliacao")]
    [RequestSizeLimit(6_000_000)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ResumoCatalogoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumoCatalogoDto>> Substituir(IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo is null || arquivo.Length == 0)
            throw new DomainException("Envie o arquivo do catálogo.");

        if (arquivo.Length > CatalogoService.TamanhoMaximoBytes)
            throw new DomainException("O arquivo do catálogo excede 5 MB.");

        await using var stream = arquivo.OpenReadStream();
        return Ok(await _service.SubstituirAsync(UsuarioLogadoId, stream, ct));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ResumoCatalogoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResumoCatalogoDto>> Obter(CancellationToken ct) =>
        Ok(await _service.ObterResumoAsync(UsuarioLogadoId, ct));
}