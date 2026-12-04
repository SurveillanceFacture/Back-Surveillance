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
[Route("api/erp")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class ErpController : ControllerBase
{
    private readonly ErpService _service;

    public ErpController(ErpService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    [HttpPut]
    [EnableRateLimiting("conciliacao")]
    [RequestSizeLimit(21_000_000)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ErpMesResumoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ErpMesResumoDto>> Substituir(IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo is null || arquivo.Length == 0)
            throw new DomainException("Envie o arquivo do ERP.");

        if (arquivo.Length > ErpService.TamanhoMaximoBytes)
            throw new DomainException("O arquivo do ERP excede 20 MB.");

        await using var stream = arquivo.OpenReadStream();
        return Ok(await _service.SubstituirAsync(UsuarioLogadoId, stream, ct));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ErpMesResumoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ErpMesResumoDto>>> Listar(CancellationToken ct) =>
        Ok(await _service.ListarAsync(UsuarioLogadoId, ct));
}
