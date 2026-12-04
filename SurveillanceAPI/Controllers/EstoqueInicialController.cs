using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Dto.UploadDto;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Controllers;

[ApiController]
[Route("api/estoque-inicial")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class EstoqueInicialController : ControllerBase
{
    private readonly EstoqueInicialService _service;
    public EstoqueInicialController(EstoqueInicialService service) => _service = service;
    private Guid UsuarioLogadoId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new DomainException("Credenciais inválidas.");

    [HttpPut]
    [EnableRateLimiting("conciliacao")]
    [RequestSizeLimit(21_000_000)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<EstoqueInicialResumoDto>> Importar(IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo is null || arquivo.Length == 0) throw new DomainException("Envie o arquivo de estoque inicial.");
        if (arquivo.Length > EstoqueInicialService.TamanhoMaximoBytes) throw new DomainException("O arquivo excede 20 MB.");
        await using var stream = arquivo.OpenReadStream();
        return Ok(await _service.ImportarAsync(UsuarioLogadoId, stream, ct));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EstoqueInicialResumoDto>>> Listar(CancellationToken ct) =>
        Ok(await _service.ListarAsync(UsuarioLogadoId, ct));
}