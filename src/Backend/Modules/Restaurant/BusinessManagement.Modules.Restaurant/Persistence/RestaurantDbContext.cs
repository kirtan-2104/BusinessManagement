using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Restaurant.Persistence;

public class RestaurantDbContext : BaseDbContext
{
    public DbSet<DiningTable> DiningTables => Set<DiningTable>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<MenuItemRecipe> MenuItemRecipes => Set<MenuItemRecipe>();
    public DbSet<RestaurantOrder> RestaurantOrders => Set<RestaurantOrder>();
    public DbSet<RestaurantOrderItem> RestaurantOrderItems => Set<RestaurantOrderItem>();
    public DbSet<KitchenOrderTicket> KitchenOrderTickets => Set<KitchenOrderTicket>();
    public DbSet<KotItem> KotItems => Set<KotItem>();

    public RestaurantDbContext(
        DbContextOptions<RestaurantDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("restaurant");

        // DiningTable
        modelBuilder.Entity<DiningTable>(b =>
        {
            b.ToTable("DiningTables");
            b.HasKey(t => t.Id);
            b.Property(t => t.SectionName).HasMaxLength(64).IsRequired();
            b.Property(t => t.TableNumber).HasMaxLength(32).IsRequired();
            b.Property(t => t.Notes).HasMaxLength(256);
            b.HasIndex(t => new { t.TenantId, t.TableNumber }).IsUnique();
            b.HasQueryFilter(t => t.TenantId == CurrentTenantId);
        });

        // MenuItem
        modelBuilder.Entity<MenuItem>(b =>
        {
            b.ToTable("MenuItems");
            b.HasKey(m => m.Id);
            b.Property(m => m.ItemCode).HasMaxLength(64).IsRequired();
            b.Property(m => m.Name).HasMaxLength(128).IsRequired();
            b.Property(m => m.Category).HasMaxLength(64).IsRequired();
            b.Property(m => m.Description).HasMaxLength(512);
            b.Property(m => m.AllergenInfo).HasMaxLength(256);
            b.Property(m => m.SellingPrice).HasPrecision(18, 2);
            b.Property(m => m.TaxRatePercent).HasPrecision(18, 2);
            b.Property(m => m.CalculatedFoodCost).HasPrecision(18, 2);
            b.Property(m => m.FoodCostPercentage).HasPrecision(18, 2);

            b.HasMany(m => m.Recipes)
                .WithOne()
                .HasForeignKey(r => r.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(m => new { m.TenantId, m.ItemCode }).IsUnique();
            b.HasQueryFilter(m => m.TenantId == CurrentTenantId);
        });

        // MenuItemRecipe
        modelBuilder.Entity<MenuItemRecipe>(b =>
        {
            b.ToTable("MenuItemRecipes");
            b.HasKey(r => r.Id);
            b.Property(r => r.IngredientName).HasMaxLength(128).IsRequired();
            b.Property(r => r.UnitOfMeasure).HasMaxLength(32).IsRequired();
            b.Property(r => r.QuantityRequired).HasPrecision(18, 4);
            b.Property(r => r.EstimatedCostPerUnit).HasPrecision(18, 4);
            b.HasQueryFilter(r => r.TenantId == CurrentTenantId);
        });

        // RestaurantOrder
        modelBuilder.Entity<RestaurantOrder>(b =>
        {
            b.ToTable("RestaurantOrders");
            b.HasKey(o => o.Id);
            b.Property(o => o.OrderNumber).HasMaxLength(64).IsRequired();
            b.Property(o => o.TableNumber).HasMaxLength(32);
            b.Property(o => o.ServerUserName).HasMaxLength(128).IsRequired();
            b.Property(o => o.CustomerName).HasMaxLength(128);
            b.Property(o => o.CustomerPhone).HasMaxLength(32);
            b.Property(o => o.Notes).HasMaxLength(512);

            b.Property(o => o.SubTotal).HasPrecision(18, 2);
            b.Property(o => o.TaxTotal).HasPrecision(18, 2);
            b.Property(o => o.DiscountPercent).HasPrecision(18, 2);
            b.Property(o => o.DiscountAmount).HasPrecision(18, 2);
            b.Property(o => o.ServiceChargePercent).HasPrecision(18, 2);
            b.Property(o => o.ServiceChargeAmount).HasPrecision(18, 2);
            b.Property(o => o.TipAmount).HasPrecision(18, 2);
            b.Property(o => o.GrandTotal).HasPrecision(18, 2);

            b.HasMany(o => o.Items)
                .WithOne()
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(o => o.Kots)
                .WithOne()
                .HasForeignKey(k => k.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
            b.HasQueryFilter(o => o.TenantId == CurrentTenantId);
        });

        // RestaurantOrderItem
        modelBuilder.Entity<RestaurantOrderItem>(b =>
        {
            b.ToTable("RestaurantOrderItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.ItemName).HasMaxLength(128).IsRequired();
            b.Property(i => i.SpecialInstructions).HasMaxLength(256);
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.TaxRatePercent).HasPrecision(18, 2);
            b.Property(i => i.TaxAmount).HasPrecision(18, 2);
            b.Property(i => i.TotalPrice).HasPrecision(18, 2);
            b.HasQueryFilter(i => i.TenantId == CurrentTenantId);
        });

        // KitchenOrderTicket
        modelBuilder.Entity<KitchenOrderTicket>(b =>
        {
            b.ToTable("KitchenOrderTickets");
            b.HasKey(k => k.Id);
            b.Property(k => k.KotNumber).HasMaxLength(64).IsRequired();
            b.Property(k => k.TableNumber).HasMaxLength(32).IsRequired();
            b.Property(k => k.Notes).HasMaxLength(256);

            b.HasMany(k => k.Items)
                .WithOne()
                .HasForeignKey(i => i.KotId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(k => new { k.TenantId, k.KotNumber });
            b.HasQueryFilter(k => k.TenantId == CurrentTenantId);
        });

        // KotItem
        modelBuilder.Entity<KotItem>(b =>
        {
            b.ToTable("KotItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.ItemName).HasMaxLength(128).IsRequired();
            b.Property(i => i.SpecialInstructions).HasMaxLength(256);
            b.HasQueryFilter(i => i.TenantId == CurrentTenantId);
        });
    }
}
