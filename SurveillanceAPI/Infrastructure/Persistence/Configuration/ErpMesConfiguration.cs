using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class ErpMesConfiguration : IEntityTypeConfiguration<ErpMes>
{
    public void Configure(EntityTypeBuilder<ErpMes> builder)
    {
        builder.ToTable("ErpMes");
        builder.HasKey(e => e.ErpMesId);
        builder.Property(e => e.ErpMesId).ValueGeneratedNever();

        builder.Property(e => e.Competencia).IsRequired().HasMaxLength(7);
        builder.Property(e => e.Conteudo).IsRequired();   // nvarchar(max)
        builder.Property(e => e.HashSha256).IsRequired().HasMaxLength(64);
        builder.Property(e => e.EnviadoEm).IsRequired();

        builder.HasOne<Loja>()
            .WithMany()
            .HasForeignKey(e => e.LojaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(e => e.EnviadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Reenviar o mesmo mês da mesma loja substitui o arquivo.
        builder.HasIndex(e => new { e.LojaId, e.Competencia }).IsUnique();
    }
}