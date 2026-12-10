using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.DivergenciaDto;
using SurveillanceAPI.Dto.UsuarioDto;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/divergencias")]

[Authorize(Roles = "Auditor,Gerente")]
public class DivergenciaController : ControllerBase
{
    private readonly DivergenciaService _service;

    public DivergenciaController(DivergenciaService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    [HttpGet]
    [ProducesResponseType(typeof(PaginaDto<DivergenciaListaItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaDto<DivergenciaListaItemDto>>> Listar(
        [FromQuery] FiltroDivergenciaDto filtro, CancellationToken ct)
    {
        return Ok(await _service.ListarAsync(filtro, UsuarioLogadoId, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(DivergenciaDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DivergenciaDetalheDto>> Obter(long id, CancellationToken ct)
    {
        return Ok(await _service.ObterAsync(id, UsuarioLogadoId, ct));
    }

    [HttpPost("{id:long}/revisao")]
    [Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(DivergenciaDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DivergenciaDetalheDto>> SolicitarRevisao(long id, CancellationToken ct)
    {
        return Ok(await _service.IniciarRevisaoAsync(id, UsuarioLogadoId, ct));
    }

    [HttpPost("{id:long}/resolver")]
    [Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(DivergenciaDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DivergenciaDetalheDto>> Resolver(
        long id, AcaoDivergenciaDto dto, CancellationToken ct)
    {
        return Ok(await _service.ResolverAsync(id, UsuarioLogadoId, dto.Observacao, ct));
    }

    [HttpPost("{id:long}/justificar")]
    [Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(DivergenciaDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DivergenciaDetalheDto>> Justificar(
        long id, AcaoDivergenciaDto dto, CancellationToken ct)
    {
        return Ok(await _service.JustificarAsync(id, UsuarioLogadoId, dto.Observacao, ct));
    }
}
