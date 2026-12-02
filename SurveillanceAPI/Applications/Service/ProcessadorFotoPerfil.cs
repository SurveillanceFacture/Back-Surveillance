using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Service;

public sealed class ProcessadorFotoPerfil
{
    public const int LimiteBytes = 2_000_000;
    private const int Lado = 256;
    private const long LimitePixels = 25_000_000;
    private static readonly HashSet<string> Formatos = new(StringComparer.OrdinalIgnoreCase) { "JPEG", "PNG", "WEBP" };

    public async Task<byte[]> ProcessarAsync(Stream entrada, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await entrada.CopyToAsync(buffer, ct);
        if (buffer.Length == 0) throw new DomainException("Arquivo vazio.");
        if (buffer.Length > LimiteBytes) throw new DomainException("A foto deve ter no máximo 2 MB.");

        try
        {
            buffer.Position = 0;
            var formato = await Image.DetectFormatAsync(buffer, ct);
            if (!Formatos.Contains(formato.Name))
                throw new DomainException("Formato não suportado. Use JPG, PNG ou WebP.");

            buffer.Position = 0;
            var info = await Image.IdentifyAsync(buffer, ct);
            if ((long)info.Width * info.Height > LimitePixels)
                throw new DomainException("Imagem grande demais.");

            buffer.Position = 0;
            using var imagem = await Image.LoadAsync(buffer, ct);
            imagem.Mutate(x => x.AutoOrient().Resize(new ResizeOptions
            {
                Size = new Size(Lado, Lado),
                Mode = ResizeMode.Crop
            }));
            imagem.Metadata.ExifProfile = null;
            imagem.Metadata.IccProfile = null;
            imagem.Metadata.XmpProfile = null;

            using var saida = new MemoryStream();
            await imagem.SaveAsync(saida, new WebpEncoder { Quality = 80 }, ct);
            return saida.ToArray();
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
        {
            throw new DomainException("O arquivo não é uma imagem válida.");
        }
    }
}