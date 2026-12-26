using MarketApp.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketApp.Api.Data;

public class MarketAppDbContext(DbContextOptions<MarketAppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<OpeningBalance> OpeningBalances => Set<OpeningBalance>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product => product.HasIndex(p => p.Code).IsUnique());

        modelBuilder.Entity<InventoryMovement>(movement =>
        {
            movement.HasOne(m => m.Product).WithMany().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.Restrict);
            movement.HasOne(m => m.Sale).WithMany().HasForeignKey(m => m.SaleId).OnDelete(DeleteBehavior.Restrict);
            // The inbound of a split points to the outbound of its packages; each outbound is split only once
            movement.HasOne(m => m.SplitFromMovement)
                .WithOne()
                .HasForeignKey<InventoryMovement>(m => m.SplitFromMovementId)
                .OnDelete(DeleteBehavior.Restrict);
            movement.ToTable(t =>
            {
                t.HasCheckConstraint("CK_InventoryMovement_Quantity_Positive", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_InventoryMovement_Amount_NonNegative", "\"Amount\" >= 0");
            });
        });

        modelBuilder.Entity<OpeningBalance>(balance =>
        {
            balance.HasIndex(b => b.Date).IsUnique();
            balance.ToTable(t => t.HasCheckConstraint("CK_OpeningBalance_Amount_NonNegative", "\"Amount\" >= 0"));
        });
    }
}
