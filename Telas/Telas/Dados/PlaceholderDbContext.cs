using Microsoft.EntityFrameworkCore;
using Telas.Modelos;

namespace Telas.Dados;

public class PlaceholderDbContext : DbContext
{
    public DbSet<MovimentacaoFinanceira> Movimentacoes => Set<MovimentacaoFinanceira>();
    public DbSet<DividaFinanciamento> Dividas => Set<DividaFinanciamento>();

    public PlaceholderDbContext()
    {
    }

    public PlaceholderDbContext(DbContextOptions<PlaceholderDbContext> options)
        : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "Placeholder.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MovimentacaoFinanceira>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Categoria).IsRequired().HasMaxLength(100);
            entity.Property(e => e.FormaPagamento).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Valor).HasConversion<double>();

            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.DataVencimento);
            entity.HasIndex(e => e.DataPagamento);
            entity.HasIndex(e => e.DividaId);
        });

        modelBuilder.Entity<DividaFinanciamento>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ValorParcela).HasConversion<double>();
            entity.Property(e => e.ValorQuitacaoAntecipada).HasConversion<double>();

            entity.HasMany(e => e.Parcelas)
                .WithOne()
                .HasForeignKey(m => m.DividaId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
