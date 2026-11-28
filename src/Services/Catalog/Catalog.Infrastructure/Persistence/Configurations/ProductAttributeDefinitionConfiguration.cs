using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class ProductAttributeDefinitionConfiguration : IEntityTypeConfiguration<ProductAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductAttributeDefinition> builder)
    {
        builder.ToTable("ProductAttributeDefinitions");
        builder.HasKey(definition => definition.Id);
        builder.Property(definition => definition.Id).ValueGeneratedNever();
        builder.Ignore(definition => definition.DomainEvents);
        builder.Property(definition => definition.Name).HasMaxLength(ProductAttributeDefinition.MaxNameLength).IsRequired();
        builder.Property(definition => definition.Code).HasMaxLength(ProductAttributeDefinition.MaxCodeLength).IsRequired();
        builder.Property(definition => definition.DataType).HasConversion<string>().HasMaxLength(32);
        builder.Property(definition => definition.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(definition => definition.UpdatedAt).HasColumnType("datetime(6)");
        builder.HasIndex(definition => new { definition.CategoryId, definition.Code }).IsUnique();
        builder.HasOne<Category>().WithMany().HasForeignKey(definition => definition.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
