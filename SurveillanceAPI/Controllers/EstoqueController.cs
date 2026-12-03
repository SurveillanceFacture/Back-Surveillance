using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Estoque;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/estoque")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class EstoqueController : ControllerBase
{
    private readonly EstoqueService _service;

    public EstoqueController(EstoqueService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    /// <summary>
    /// Estoque de cada produto ao fim de um mês (AAAA-MM; padrão: último mês de ERP guardado), pelas notas
    /// e no ERP, com a diferença explicada por causa e a custo de referência. Aponta estoque negativo.
    /// </summary>
    [HttpGet]
    [EnableRateLimiting("conciliacao")]
    [ProducesResponseType(typeof(ResultadoEstoque), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResultadoEstoque>> Obter([FromQuery] string? ate, CancellationToken ct)
        => Ok(await _service.CalcularAsync(UsuarioLogadoId, ate, ct));
}