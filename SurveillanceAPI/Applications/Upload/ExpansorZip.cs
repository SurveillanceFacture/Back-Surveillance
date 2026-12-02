using System.IO.Compression;
using SurveillanceAPI.Exceptions;

namespace SurveillanceAPI.Applications.Upload;

public sealed record ResultadoExpansao(IReadOnlyList<ArquivoXmlEnviado> Arquivos, int Ignorados);


public static class ExpansorZip
{
    public const int MaximoEntradas = 6000;
    public const long MaximoBytesDescompactados = 200_000_000;

    public static bool EhZip(byte[] conteudo) =>
        conteudo.Length >= 4 && conteudo[0] == 0x50 && conteudo[1] == 0x4B
        && conteudo[2] == 0x03 && conteudo[3] == 0x04;

    public static ResultadoExpansao Expandir(
        byte[] conteudo,
        int maximoEntradas = MaximoEntradas,
        long maximoBytes = MaximoBytesDescompactados)
    {
        var arquivos = new List<ArquivoXmlEnviado>();
        var ignorados = 0;
        long total = 0;

        try
        {
            using var memoria = new MemoryStream(conteudo, writable: false);
            using var zip = new ZipArchive(memoria, ZipArchiveMode.Read);

            if (zip.Entries.Count > maximoEntradas)
                throw new DomainException($"O ZIP tem mais de {maximoEntradas} arquivos.");

            foreach (var entrada in zip.Entries)
            {
                if (entrada.Name.Length == 0) continue;   // pasta

                var ehXml = entrada.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
                var lixo = entrada.FullName.StartsWith("__MACOSX/", StringComparison.Ordinal)
                           || entrada.Name.StartsWith("._", StringComparison.Ordinal);

                if (!ehXml || lixo)
                {
                    ignorados++;
                    continue;
                }

                // Lê no máximo limite + 1 byte: o serviço recusa o arquivo grande com mensagem própria.
                var limite = UploadAnaliseService.TamanhoMaximoArquivo + 1;
                using var origem = entrada.Open();
                using var destino = new MemoryStream();
                var buffer = new byte[81_920];

                while (destino.Length < limite)
                {
                    var quer = (int)Math.Min(buffer.Length, limite - destino.Length);
                    var lidos = origem.Read(buffer, 0, quer);
                    if (lidos == 0) break;
                    destino.Write(buffer, 0, lidos);
                }

                total += destino.Length;
                if (total > maximoBytes)
                    throw new DomainException("O conteúdo descompactado do ZIP é grande demais.");

                arquivos.Add(new ArquivoXmlEnviado(entrada.FullName, destino.ToArray()));
            }
        }
        catch (InvalidDataException)
        {
            throw new DomainException("O ZIP está corrompido ou não pôde ser lido.");
        }
        catch (NotSupportedException)
        {
            throw new DomainException("O ZIP usa um recurso não suportado (senha, por exemplo).");
        }

        return new ResultadoExpansao(arquivos, ignorados);
    }
}