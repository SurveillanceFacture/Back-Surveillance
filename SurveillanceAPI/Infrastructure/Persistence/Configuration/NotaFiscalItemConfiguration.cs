// NotaFiscalItemRegistroConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class NotaFiscalItemRegistroConfiguration : IEntityTypeConfiguration<NotaFiscalItemRegistro>
{
    public void Configure(EntityTypeBuilder<NotaFiscalItemRegistro> builder)
    {
        builder.ToTable("NotaFiscalItemRegistro");
        builder.HasKey(i => i.NotaFiscalItemRegistroId);
        builder.Property(i => i.NotaFiscalItemRegistroId).ValueGeneratedOnAdd();

        builder.Property(i => i.Ean).IsRequired().HasMaxLength(14);
        builder.Property(i => i.CodigoProdutoXml).IsRequired().HasMaxLength(60);
        builder.Property(i => i.CodigoProduto).HasMaxLength(30);
        builder.Property(i => i.Cfop).IsRequired().HasMaxLength(4);
        builder.Property(i => i.Ncm).IsRequired().HasMaxLength(8);
        builder.Property(i => i.Unidade).IsRequired().HasMaxLength(6);
        builder.Property(i => i.Quantidade).HasPrecision(18, 4);
        builder.Property(i => i.ValorUnitario).HasPrecision(18, 6);
        builder.Property(i => i.ValorTotal).HasPrecision(18, 2);
        builder.Property(i => i.QuantidadeEstoque).HasPrecision(18, 4);

        builder.HasIndex(i => i.CodigoProduto);
    }
}