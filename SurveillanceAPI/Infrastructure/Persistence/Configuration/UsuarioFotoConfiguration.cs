using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class UsuarioFotoConfiguration : IEntityTypeConfiguration<UsuarioFoto>
{
    public void Configure(EntityTypeBuilder<UsuarioFoto> builder)
    {
        builder.ToTable("UsuarioFoto");
        builder.HasKey(f => f.UsuarioId);
        builder.Property(f => f.Conteudo).IsRequired();          // varbinary(max)
        builder.Property(f => f.ContentType).IsRequired().HasMaxLength(50);
        builder.Property(f => f.Hash).IsRequired().HasMaxLength(64);
        builder.HasOne<Usuario>().WithOne()
            .HasForeignKey<UsuarioFoto>(f => f.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}