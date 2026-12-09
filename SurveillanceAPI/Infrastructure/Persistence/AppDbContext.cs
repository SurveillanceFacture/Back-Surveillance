using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SurveillanceAPI.Domains;
using SurveillanceAPI.Domains.Entities;

namespace SurveillanceAPI.Infraestructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<TipoUsuario> TiposUsuario => Set<TipoUsuario>();
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<UsuarioFoto> UsuarioFotos => Set<UsuarioFoto>();
    public DbSet<NotaFiscalRegistro> NotasFiscaisRegistradas => Set<NotaFiscalRegistro>();
    public DbSet<EventoFiscalRegistro> EventosFiscais => Set<EventoFiscalRegistro>();
    public DbSet<CatalogoProduto> CatalogoProdutos => Set<CatalogoProduto>();
    public DbSet<ErpMes> ErpMeses => Set<ErpMes>();
    public DbSet<EstoqueInicial> EstoquesIniciais => Set<EstoqueInicial>();
    public DbSet<EstoqueInicialItem> EstoqueInicialItens => Set<EstoqueInicialItem>();
    public DbSet<Comparacao> Comparacoes => Set<Comparacao>();
    public DbSet<Divergencia> Divergencias => Set<Divergencia>();
    public DbSet<HistoricoDivergencia> HistoricosDivergencia => Set<HistoricoDivergencia>();
    public DbSet<CorrecaoErp> CorrecoesErp => Set<CorrecaoErp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);


        modelBuilder.Entity<Comparacao>()
            .Property(c => c.ComparacaoId)
            .UseHiLo("ComparacaoIdSeq")
            .ValueGeneratedOnAdd();


        modelBuilder.Entity<Divergencia>()
            .Property(d => d.DivergenciaId)
            .UseHiLo("DivergenciaIdSeq")
            .ValueGeneratedOnAdd();
    }
    protected override void ConfigureConventions(ModelConfigurationBuilder cb)
    {
        cb.Properties<DateTime>().HaveConversion<UtcConverter>();
        cb.Properties<DateTime?>().HaveConversion<UtcNullableConverter>();
    }

    public sealed class UtcConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcConverter() : base(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)) { }
    }

    public sealed class UtcNullableConverter : ValueConverter<DateTime?, DateTime?>
    {
        public UtcNullableConverter() : base(
            v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v) { }
    }
}