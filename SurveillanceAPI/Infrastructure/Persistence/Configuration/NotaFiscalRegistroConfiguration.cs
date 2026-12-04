// NotaFiscalRegistroConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class NotaFiscalRegistroConfiguration : IEntityTypeConfiguration<NotaFiscalRegistro>
{
    public void Configure(EntityTypeBuilder<NotaFiscalRegistro> builder)
    {
        builder.ToTable("NotaFiscalRegistro");
        builder.HasKey(n => n.NotaFiscalRegistroId);
        builder.Property(n => n.NotaFiscalRegistroId).ValueGeneratedNever();

        builder.Property(n => n.Chave).IsRequired().HasMaxLength(44);
        builder.Property(n => n.Tipo).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(n => n.Competencia).IsRequired().HasMaxLength(7);
        builder.Property(n => n.CnpjEmitente).IsRequired().HasMaxLength(14);
        builder.Property(n => n.NomeEmitente).HasMaxLength(150);
        builder.Property(n => n.CnpjDestinatario).HasMaxLength(14);
        builder.Property(n => n.ValorTotal).HasPrecision(18, 2);
        builder.Property(n => n.StatusProtocolo).HasMaxLength(5);
        builder.Property(n => n.HashXml).IsRequired().HasMaxLength(64);

        builder.HasOne<Loja>().WithMany().HasForeignKey(n => n.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(n => n.AuditorUsuarioId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(n => n.Itens)
            .WithOne()
            .HasForeignKey(i => i.NotaFiscalRegistroId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(n => n.Itens).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(n => new { n.LojaId, n.Chave }).IsUnique();
        builder.HasIndex(n => new { n.AuditorUsuarioId, n.Competencia, n.Tipo });
    }
}