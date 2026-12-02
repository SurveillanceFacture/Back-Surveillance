using System.IO.Compression;
using System.Text;
using SurveillanceAPI.Applications.Upload;
using SurveillanceAPI.Exceptions;
using Xunit;

namespace SurveillanceAPI.Test;

public class ExpansorZipTests
{
    private static byte[] Zip(params (string Nome, string Conteudo)[] entradas)
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (nome, conteudo) in entradas)
            {
                var entrada = zip.CreateEntry(nome);
                using var escrita = new StreamWriter(entrada.Open(), new UTF8Encoding(false));
                escrita.Write(conteudo);
            }
        }
        return memoria.ToArray();
    }

    [Fact]
    public void Reconhece_zip_pelo_cabecalho()
    {
        Assert.True(ExpansorZip.EhZip(Zip(("a.xml", "<a/>"))));
        Assert.False(ExpansorZip.EhZip(Encoding.UTF8.GetBytes("<a/>")));
        Assert.False(ExpansorZip.EhZip(Array.Empty<byte>()));
    }

    [Fact]
    public void Extrai_xmls_e_ignora_o_resto()
    {
        var zip = Zip(
            ("2026-07/a.xml", "<a/>"),
            ("2026-07/b.XML", "<b/>"),
            ("leia-me.txt", "oi"),
            ("__MACOSX/c.xml", "lixo"),
            ("2026-07/._d.xml", "lixo"));

        var r = ExpansorZip.Expandir(zip);

        Assert.Equal(2, r.Arquivos.Count);
        Assert.Equal(3, r.Ignorados);
        Assert.Contains(r.Arquivos, a => a.Nome == "2026-07/a.xml");
    }

    [Fact]
    public void Recusa_zip_com_entradas_demais()
    {
        var zip = Zip(("a.xml", "<a/>"), ("b.xml", "<b/>"), ("c.xml", "<c/>"));

        var ex = Assert.Throws<DomainException>(() => ExpansorZip.Expandir(zip, maximoEntradas: 2));
        Assert.Contains("mais de 2", ex.Message);
    }

    [Fact]
    public void Recusa_zip_que_descompacta_alem_do_limite()
    {
        var zip = Zip(("a.xml", new string('x', 600)), ("b.xml", new string('x', 600)));

        Assert.Throws<DomainException>(() => ExpansorZip.Expandir(zip, maximoBytes: 1000));
    }

    [Fact]
    public void Entrada_maior_que_o_limite_chega_cortada_para_o_servico_recusar()
    {
        var zip = Zip(("grande.xml", new string('x', UploadAnaliseService.TamanhoMaximoArquivo + 500)));

        var r = ExpansorZip.Expandir(zip);

        Assert.Equal(UploadAnaliseService.TamanhoMaximoArquivo + 1, r.Arquivos[0].Conteudo.Length);
    }

    [Fact]
    public void Zip_corrompido_vira_erro_de_dominio()
    {
        var zip = Zip(("a.xml", "<a/>"));
        var estragado = zip.Take(zip.Length / 2).ToArray();

        Assert.Throws<DomainException>(() => ExpansorZip.Expandir(estragado));
    }
}