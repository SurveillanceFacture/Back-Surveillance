using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Fechamento;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/fechamento")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class FechamentoController : ControllerBase
{
    private readonly FechamentoService _service;

    public FechamentoController(FechamentoService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

   
    [HttpGet]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(ResultadoFechamento), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResultadoFechamento>> Obter(
        [FromQuery] string? inicio, [FromQuery] string? fim, CancellationToken ct)
        => Ok(await _service.CalcularAsync(UsuarioLogadoId, inicio, fim, ct));
}