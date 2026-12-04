using SkiaSharp;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Service;

public sealed class ProcessadorFotoPerfil
{
    public const int LimiteBytes = 2_000_000;
    private const int Lado = 256;
    private const long LimitePixels = 25_000_000;

    private static readonly HashSet<SKEncodedImageFormat> Formatos = new()
    {
        SKEncodedImageFormat.Jpeg,
        SKEncodedImageFormat.Png,
        SKEncodedImageFormat.Webp
    };

    public async Task<byte[]> ProcessarAsync(Stream entrada, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await entrada.CopyToAsync(buffer, ct);
        if (buffer.Length == 0) throw new DomainException("Arquivo vazio.");
        if (buffer.Length > LimiteBytes) throw new DomainException("A foto deve ter no máximo 2 MB.");

        buffer.Position = 0;
        using var codec = SKCodec.Create(buffer);
        if (codec is null)
            throw new DomainException("O arquivo não é uma imagem válida.");

        if (!Formatos.Contains(codec.EncodedFormat))
            throw new DomainException("Formato não suportado. Use JPG, PNG ou WebP.");

        var info = codec.Info;
        if ((long)info.Width * info.Height > LimitePixels)
            throw new DomainException("Imagem grande demais.");

        using var original = SKBitmap.Decode(codec);
        if (original is null)
            throw new DomainException("O arquivo não é uma imagem válida.");

        using var orientada = AplicarOrientacaoExif(original, codec.EncodedOrigin);
        using var recortada = RedimensionarComCrop(orientada, Lado);

        using var imagem = SKImage.FromBitmap(recortada);
        using var dados = imagem.Encode(SKEncodedImageFormat.Webp, 80)
            ?? throw new DomainException("Não foi possível codificar a imagem.");

        return dados.ToArray();
    }

    private static SKBitmap AplicarOrientacaoExif(SKBitmap bitmap, SKEncodedOrigin origem)
    {
        if (origem is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
            return bitmap.Copy();

        var trocaEixos = origem is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        var largura = trocaEixos ? bitmap.Height : bitmap.Width;
        var altura = trocaEixos ? bitmap.Width : bitmap.Height;

        var resultado = new SKBitmap(largura, altura, bitmap.ColorType, bitmap.AlphaType);
        using var canvas = new SKCanvas(resultado);

        switch (origem)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Scale(-1, 1, largura / 2f, altura / 2f);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.RotateDegrees(180, largura / 2f, altura / 2f);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Scale(1, -1, largura / 2f, altura / 2f);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.Translate(largura, 0);
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(largura, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(0, altura);
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(270);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, altura);
                canvas.RotateDegrees(270);
                break;
        }

        using var imgOrigem = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(imgOrigem, 0, 0, new SKSamplingOptions());

        return resultado;
    }

    private static SKBitmap RedimensionarComCrop(SKBitmap origem, int lado)
    {
        var menorLado = Math.Min(origem.Width, origem.Height);
        var x = (origem.Width - menorLado) / 2;
        var y = (origem.Height - menorLado) / 2;

        using var quadrada = new SKBitmap(menorLado, menorLado, origem.ColorType, origem.AlphaType);
        if (!origem.ExtractSubset(quadrada, SKRectI.Create(x, y, menorLado, menorLado)))
            throw new DomainException("O arquivo não é uma imagem válida.");

        return quadrada.Resize(
            new SKImageInfo(lado, lado, origem.ColorType, origem.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new DomainException("Não foi possível redimensionar a imagem.");
    }
}