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
[Route("api/analises")]
[Authorize(Roles = nameof(TipoUsuarioEnum.Auditor))]
public class AnaliseController : ControllerBase
{
    private readonly UploadAnaliseService _service;

    public AnaliseController(UploadAnaliseService service) => _service = service;

    private Guid UsuarioLogadoId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new DomainException("Credenciais Invalidas");

    
    [HttpPost]
    [EnableRateLimiting("conciliacao")]
    [RequestSizeLimit(130_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 130_000_000)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ResultadoUploadDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResultadoUploadDto>> Analisar(List<IFormFile> arquivos, CancellationToken ct)
    {
        if (arquivos is null || arquivos.Count == 0)
            throw new DomainException("Envie ao menos um arquivo.");

        if (arquivos.Count > UploadAnaliseService.MaximoArquivos)
            throw new DomainException($"Envie no máximo {UploadAnaliseService.MaximoArquivos} arquivos por vez.");

        var enviados = new List<ArquivoXmlEnviado>(arquivos.Count);
        foreach (var arquivo in arquivos)
        {
            var ehZip = arquivo.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            var limite = ehZip ? UploadAnaliseService.TamanhoMaximoZip : UploadAnaliseService.TamanhoMaximoArquivo;
            enviados.Add(new ArquivoXmlEnviado(arquivo.FileName, await LerLimitadoAsync(arquivo, limite, ct)));
        }

        return Ok(await _service.AnalisarAsync(UsuarioLogadoId, enviados, ct));
    }

    private static async Task<byte[]> LerLimitadoAsync(IFormFile arquivo, int limiteBytes, CancellationToken ct)
    {
        var limite = limiteBytes + 1;
        await using var stream = arquivo.OpenReadStream();
        using var memoria = new MemoryStream();
        var buffer = new byte[81_920];

        while (memoria.Length < limite)
        {
            var quer = (int)Math.Min(buffer.Length, limite - memoria.Length);
            var lidos = await stream.ReadAsync(buffer.AsMemory(0, quer), ct);
            if (lidos == 0) break;
            memoria.Write(buffer, 0, lidos);
        }

        return memoria.ToArray();
    }
}
