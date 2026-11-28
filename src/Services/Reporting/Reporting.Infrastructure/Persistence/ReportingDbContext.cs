using Microsoft.EntityFrameworkCore;

namespace Reporting.Infrastructure.Persistence;

public sealed class ReportingDbContext : DbContext
{
    public ReportingDbContext(DbContextOptions<ReportingDbContext> options) : base(options)
    {
    }

    public DbSet<CatalogItemEntity> CatalogItems => Set<CatalogItemEntity>();
    public DbSet<SaleEntity> Sales => Set<SaleEntity>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogItemEntity>(entity =>
        {
            entity.ToTable("catalog_items");
            entity.HasKey(item => item.ProductId);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(32).IsRequired();
            entity.HasMany(item => item.Variants).WithOne().HasForeignKey(variant => variant.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CatalogVariantEntity>(entity =>
        {
            entity.ToTable("catalog_variants");
            entity.HasKey(variant => variant.VariantId);
            entity.Property(variant => variant.Sku).HasMaxLength(64).IsRequired();
            entity.Property(variant => variant.Currency).HasMaxLength(3).IsRequired();
            entity.Property(variant => variant.Amount).HasColumnType("numeric(18,2)");
            entity.HasIndex(variant => variant.ProductId);
        });

        modelBuilder.Entity<SaleEntity>(entity =>
        {
            entity.ToTable("sales");
            entity.HasKey(sale => sale.OrderId);
            entity.Property(sale => sale.Status).HasMaxLength(32).IsRequired();
            entity.Property(sale => sale.Currency).HasMaxLength(3).IsRequired();
            entity.Property(sale => sale.Total).HasColumnType("numeric(18,2)");
            entity.Property(sale => sale.CancelReason).HasMaxLength(500);
            entity.Property(sale => sale.PlacedAt).HasColumnType("timestamp without time zone");
            entity.Property(sale => sale.ConfirmedAt).HasColumnType("timestamp without time zone");
            entity.Property(sale => sale.CancelledAt).HasColumnType("timestamp without time zone");
            entity.HasIndex(sale => sale.ConfirmedAt);
            entity.HasMany(sale => sale.Lines).WithOne().HasForeignKey(line => line.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SaleLineEntity>(entity =>
        {
            entity.ToTable("sale_lines");
            entity.HasKey(line => new { line.OrderId, line.VariantId });
            entity.Property(line => line.Sku).HasMaxLength(64).IsRequired();
            entity.Property(line => line.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(line => line.Currency).HasMaxLength(3).IsRequired();
            entity.Property(line => line.UnitPrice).HasColumnType("numeric(18,2)");
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.ToTable("inbox");
            entity.HasKey(message => message.EventId);
            entity.Property(message => message.Type).HasMaxLength(80).IsRequired();
            entity.Property(message => message.ProcessedAt).HasColumnType("timestamp without time zone");
        });
    }
}

public sealed class CatalogItemEntity
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public long Version { get; set; }
    public List<CatalogVariantEntity> Variants { get; set; } = [];
}

public sealed class CatalogVariantEntity
{
    public Guid VariantId { get; set; }
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public bool IsActive { get; set; }
    public int Quantity { get; set; }
    public int ReservedQuantity { get; set; }
    public long InventoryVersion { get; set; }
}

public sealed class SaleEntity
{
    public Guid OrderId { get; set; }
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public string Currency { get; set; } = "";
    public string? CancelReason { get; set; }
    public DateTime? PlacedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public long Version { get; set; }
    public List<SaleLineEntity> Lines { get; set; } = [];
}

public sealed class SaleLineEntity
{
    public Guid OrderId { get; set; }
    public Guid VariantId { get; set; }
    public string Sku { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class InboxMessage
{
    public Guid EventId { get; set; }
    public string Type { get; set; } = "";
    public DateTime ProcessedAt { get; set; }
}
