using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Ranking;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/ranking")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class RankingController : ControllerBase
{
    private readonly RankingService _service;

    public RankingController(RankingService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    
    [HttpGet]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(ResultadoRanking), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResultadoRanking>> Obter(
        [FromQuery] string? inicio, [FromQuery] string? fim, CancellationToken ct)
        => Ok(await _service.CalcularAsync(UsuarioLogadoId, inicio, fim, ct));
}