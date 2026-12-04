using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurveillanceAPI.Domains.Entities;

namespace SurveillanceAPI.Infraestructure.Persistence.Configuration;

public class DivergenciaConfiguration : IEntityTypeConfiguration<Divergencia>
{
    public void Configure(EntityTypeBuilder<Divergencia> builder)
    {
        builder.ToTable("Divergencia");
        builder.HasKey(d => d.DivergenciaId);
        builder.Property(d => d.DivergenciaId).ValueGeneratedNever();
        builder.Property(d => d.CodigoProduto).HasMaxLength(500);
        builder.Property(d => d.Ean).HasMaxLength(500);
        builder.Property(d => d.TipoDivergencia).IsRequired().HasMaxLength(100);
        builder.Property(d => d.CampoComparado).IsRequired().HasMaxLength(200);
        builder.Property(d => d.ValorXml).HasMaxLength(500);
        builder.Property(d => d.ValorJson).HasMaxLength(500);
        builder.Property(d => d.ImpactoFinanceiro).HasPrecision(18, 2).IsRequired();
        builder.Property(d => d.Descricao).HasMaxLength(500);
        builder.Property(d => d.AcaoRecomendada).HasMaxLength(500);
        builder.Property(d => d.Observacao).HasMaxLength(1000);
        builder.Property(d => d.ValorJson).HasMaxLength(500);
        builder.Property(d => d.Ean).HasMaxLength(14);
        builder.Property(d => d.CodigoProduto).HasMaxLength(60);
        builder.Property(d => d.Cfop).HasMaxLength(4);
        builder.Property(d => d.Transcricao).HasMaxLength(4000);
        builder.Property(d => d.MotivoSemCorrecao).HasMaxLength(300);
        builder.Property(d => d.Tipo).HasMaxLength(60);
        builder.Property(d => d.ImpactoFinanceiro).HasPrecision(18, 2);
        builder.Property(d => d.ImpactoUnidades).HasPrecision(18, 4);
        builder.Property(d => d.PorQueImporta).HasMaxLength(300);
        builder.Property(d => d.DataDeteccao).IsRequired();

        builder.Property(d => d.Gravidade).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(d => d.ResolvidoPorUsuario)
            .WithMany()
            .HasForeignKey(d => d.ResolvidoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Historico)
            .WithOne(h => h.Divergencia)
            .HasForeignKey(h => h.DivergenciaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(d => d.Historico).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(d => new { d.ComparacaoId, d.CampoComparado });
        builder.HasIndex(d => d.Status);
        builder.HasIndex(d => d.Tipo);
    }
}