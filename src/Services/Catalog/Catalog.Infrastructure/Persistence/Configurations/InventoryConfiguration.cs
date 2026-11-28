using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("Inventories");
        builder.HasKey(inventory => inventory.Id);
        builder.Property(inventory => inventory.Id).ValueGeneratedNever();
        builder.Ignore(inventory => inventory.Available);
        builder.Property(inventory => inventory.Version).IsConcurrencyToken();
        builder.Property(inventory => inventory.UpdatedAt).HasColumnType("datetime(6)");
        builder.HasIndex(inventory => inventory.VariantId).IsUnique();
    }
}
