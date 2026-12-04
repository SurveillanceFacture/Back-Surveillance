namespace SurveillanceAPI.Domains;

public class UsuarioFoto
{
    public Guid UsuarioId { get; private set; }
    public byte[] Conteudo { get; private set; } = null!;
    public string ContentType { get; private set; } = "image/webp";
    public string Hash { get; private set; } = null!;   // para ETag
    public DateTime AtualizadoEm { get; private set; }

    private UsuarioFoto() { }

    public UsuarioFoto(Guid usuarioId, byte[] conteudo)
    {
        UsuarioId = usuarioId;
        Substituir(conteudo);
    }

    public void Substituir(byte[] conteudo)
    {
        Conteudo = conteudo;
        Hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(conteudo));
        AtualizadoEm = DateTime.UtcNow;
    }
}