using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Service;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.ApiUpload.Conciliacao;

namespace SurveillanceAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Auditor")]
public class ConciliacaoController : ControllerBase
{
    private const string Auditor = nameof(TipoUsuarioEnum.Auditor);
    private readonly ConciliacaoService _conciliacaoService;

    public ConciliacaoController(ConciliacaoService conciliacaoService)
    {
        _conciliacaoService = conciliacaoService;
    }

    [HttpPost]
    [Authorize(Roles = Auditor)]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Conciliar(
        [FromQuery] long comparacaoId,
        [FromBody] ConciliacaoRequestDto request,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100)] int limite = 10,
        CancellationToken ct = default)
    {
        var resultadoLimitado = await _conciliacaoService.ConciliarEPersistirAsync(
            comparacaoId, request, limite, ct);

        return Ok(resultadoLimitado);
    }

    [HttpGet("{comparacaoId:long}/divergencias")]
    [Authorize(Roles = Auditor)]
    public async Task<IActionResult> ListarDivergencias(
        [FromRoute] long comparacaoId,
        CancellationToken ct = default)
    {
        var divergencias = await _conciliacaoService.ListarDivergenciasAsync(comparacaoId, ct);
        return Ok(divergencias);
    }
}
