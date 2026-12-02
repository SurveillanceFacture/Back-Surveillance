using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class CatalogoProdutoConfiguration : IEntityTypeConfiguration<CatalogoProduto>
{
    public void Configure(EntityTypeBuilder<CatalogoProduto> builder)
    {
        builder.ToTable("CatalogoProduto");
        builder.HasKey(p => p.CatalogoProdutoId);
        builder.Property(p => p.CatalogoProdutoId).ValueGeneratedNever();

        builder.Property(p => p.Codigo).IsRequired().HasMaxLength(30);
        builder.Property(p => p.Ean).IsRequired().HasMaxLength(14);
        builder.Property(p => p.Descricao).IsRequired().HasMaxLength(300);
        builder.Property(p => p.Ncm).IsRequired().HasMaxLength(8);
        builder.Property(p => p.CustoReferencia).HasPrecision(18, 4);
        builder.Property(p => p.UnidadeEstoque).IsRequired().HasMaxLength(6);
        builder.Property(p => p.UnidadeCompra).IsRequired().HasMaxLength(6);
        builder.Property(p => p.Fator).HasPrecision(18, 4);
        builder.Property(p => p.AtualizadoEm).IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(p => p.AuditorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // O código do produto é único dentro do catálogo de cada auditor.
        builder.HasIndex(p => new { p.AuditorUsuarioId, p.Codigo }).IsUnique();
        builder.HasIndex(p => new { p.AuditorUsuarioId, p.Ean });
    }
}