using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class EstoqueInicialConfiguration : IEntityTypeConfiguration<EstoqueInicial>
{
    public void Configure(EntityTypeBuilder<EstoqueInicial> builder)
    {
        builder.ToTable("EstoqueInicial");
        builder.HasKey(e => e.EstoqueInicialId);
        builder.Property(e => e.EstoqueInicialId).ValueGeneratedNever();
        builder.Property(e => e.DataReferencia).HasColumnType("date").IsRequired();
        builder.Property(e => e.Unidade).HasMaxLength(6).IsRequired();
        builder.Property(e => e.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(e => e.TotalItens).IsRequired();
        builder.Property(e => e.EnviadoEm).IsRequired();
        builder.HasOne<Loja>().WithMany().HasForeignKey(e => e.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(e => e.EnviadoPorUsuarioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Itens).WithOne().HasForeignKey(i => i.EstoqueInicialId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Itens).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(e => new { e.LojaId, e.DataReferencia }).IsUnique();
    }
}