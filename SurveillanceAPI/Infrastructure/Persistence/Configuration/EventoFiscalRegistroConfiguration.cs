// EventoFiscalRegistroConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class EventoFiscalRegistroConfiguration : IEntityTypeConfiguration<EventoFiscalRegistro>
{
    public void Configure(EntityTypeBuilder<EventoFiscalRegistro> builder)
    {
        builder.ToTable("EventoFiscalRegistro");
        builder.HasKey(e => e.EventoFiscalRegistroId);
        builder.Property(e => e.EventoFiscalRegistroId).ValueGeneratedNever();

        builder.Property(e => e.Chave).IsRequired().HasMaxLength(44);
        builder.Property(e => e.TipoEvento).IsRequired().HasMaxLength(6);
        builder.Property(e => e.Protocolo).HasMaxLength(30);
        builder.Property(e => e.CStat).HasMaxLength(5);

        builder.HasOne<Usuario>().WithMany().HasForeignKey(e => e.AuditorUsuarioId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.AuditorUsuarioId, e.Chave, e.TipoEvento }).IsUnique();
    }
}