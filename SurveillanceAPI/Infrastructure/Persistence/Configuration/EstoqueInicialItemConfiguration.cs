using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class EstoqueInicialItemConfiguration : IEntityTypeConfiguration<EstoqueInicialItem>
{
    public void Configure(EntityTypeBuilder<EstoqueInicialItem> builder)
    {
        builder.ToTable("EstoqueInicialItem");
        builder.HasKey(i => i.EstoqueInicialItemId);
        builder.Property(i => i.EstoqueInicialItemId).ValueGeneratedNever();
        builder.Property(i => i.CodigoProduto).HasMaxLength(30).IsRequired();
        builder.Property(i => i.Quantidade).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(i => new { i.EstoqueInicialId, i.CodigoProduto }).IsUnique();
    }
}