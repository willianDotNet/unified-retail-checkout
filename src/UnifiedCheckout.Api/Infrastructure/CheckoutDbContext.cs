using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Api.Infrastructure;

public sealed class CheckoutDbContext(DbContextOptions<CheckoutDbContext> options) : DbContext(options)
{
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StoreInventory> StoreInventories => Set<StoreInventory>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ReturnRecord> ReturnRecords => Set<ReturnRecord>();
    public DbSet<ReconciliationLog> ReconciliationLogs => Set<ReconciliationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Store>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasMaxLength(32);
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.City).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.HasKey(x => x.Sku);
            b.Property(x => x.Sku).HasMaxLength(40);
            b.Property(x => x.Name).HasMaxLength(160).IsRequired();
            b.Property(x => x.Category).HasMaxLength(80).IsRequired();
            b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        });

        modelBuilder.Entity<StoreInventory>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.StoreId, x.Sku }).IsUnique();
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.Store).WithMany().HasForeignKey(x => x.StoreId);
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.Sku);
        });

        modelBuilder.Entity<Order>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.OrderNumber).IsUnique();
            b.Property(x => x.OrderNumber).HasMaxLength(32).IsRequired();
            b.Property(x => x.StoreId).HasMaxLength(32).IsRequired();
            b.Property(x => x.GrossSubtotal).HasPrecision(12, 2);
            b.Property(x => x.ItemDiscountTotal).HasPrecision(12, 2);
            b.Property(x => x.CouponDiscountTotal).HasPrecision(12, 2);
            b.Property(x => x.FinalTotal).HasPrecision(12, 2);
            b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Returns).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.UnitPrice).HasPrecision(12, 2);
            b.Property(x => x.LineDiscount).HasPrecision(12, 2);
            b.Property(x => x.LineTotal).HasPrecision(12, 2);
        });

        modelBuilder.Entity<ReturnRecord>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.RefundAmount).HasPrecision(12, 2);
        });

        modelBuilder.Entity<ReconciliationLog>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.EventType).HasMaxLength(64).IsRequired();
        });
    }
}
