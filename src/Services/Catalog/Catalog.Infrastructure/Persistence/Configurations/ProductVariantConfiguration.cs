using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants");
        builder.HasKey(variant => variant.Id);
        builder.Property(variant => variant.Id).ValueGeneratedNever();
        builder.Property(variant => variant.Sku).HasConversion(sku => sku.Value, value => new Sku(value)).HasMaxLength(Sku.MaxLength).IsRequired();
        builder.Property(variant => variant.Name).HasMaxLength(200).IsRequired();
        builder.ComplexProperty(variant => variant.Price, price =>
        {
            price.Property(money => money.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            price.Property(money => money.Currency).HasColumnName("PriceCurrency").HasMaxLength(3).IsRequired();
        });
        builder.Property(variant => variant.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(variant => variant.UpdatedAt).HasColumnType("datetime(6)");
        builder.HasIndex(variant => variant.Sku).IsUnique();
        builder.HasIndex(variant => variant.ProductId);
        builder.HasOne(variant => variant.Inventory).WithOne().HasForeignKey<Inventory>(inventory => inventory.VariantId).OnDelete(DeleteBehavior.Cascade);
    }
}
