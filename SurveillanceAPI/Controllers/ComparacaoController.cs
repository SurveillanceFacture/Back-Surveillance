using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ComparacaoDto;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/comparacoes")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class ComparacaoController : ControllerBase
{
    private readonly DiagnosticoService _service;

    public ComparacaoController(DiagnosticoService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    /// <summary>
    /// Tela "Diagnósticos da IA": resumo, risco fiscal e um card por divergência, com a situação da correção.
    /// O id vem de POST /api/correcoes/propor (comparacaoId) ou de GET /api/divergencias/{id} (comparacaoId).
    /// </summary>
    [HttpGet("{id:long}/diagnostico")]
    [ProducesResponseType(typeof(DiagnosticoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DiagnosticoDto>> Diagnostico(long id, CancellationToken ct)
    {
        return Ok(await _service.ObterAsync(id, UsuarioLogadoId, ct));
    }
}