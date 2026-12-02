using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.DashboardDto;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class DashboardController : ControllerBase
{
    private readonly DashboardService _service;

    public DashboardController(DashboardService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    /// <summary>Cartões do Painel Executivo: notas analisadas, validadas e divergências.</summary>
    [HttpGet("resumo")]
    [ProducesResponseType(typeof(DashboardResumoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DashboardResumoDto>> Resumo(
        [FromQuery] FiltroDashboardDto filtro, CancellationToken ct)
    {
        return Ok(await _service.ResumoAsync(filtro, UsuarioLogadoId, ct));
    }

    /// <summary>Série mensal do gráfico "Evolução do lançamento de notas".</summary>
    [HttpGet("evolucao")]
    [ProducesResponseType(typeof(DashboardEvolucaoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DashboardEvolucaoDto>> Evolucao(
        [FromQuery] FiltroDashboardDto filtro, CancellationToken ct)
    {
        return Ok(await _service.EvolucaoAsync(filtro, UsuarioLogadoId, ct));
    }
}