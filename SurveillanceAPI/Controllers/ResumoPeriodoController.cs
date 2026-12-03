using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Resumo;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/resumo-periodo")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class ResumoPeriodoController : ControllerBase
{
    private readonly ResumoPeriodoService _service;

    public ResumoPeriodoController(ResumoPeriodoService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");
    
    [HttpGet]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(ResumoPeriodoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumoPeriodoDto>> Obter(
        [FromQuery] string? inicio, [FromQuery] string? fim, CancellationToken ct)
        => Ok(await _service.GerarAsync(UsuarioLogadoId, inicio, fim, ct));
}