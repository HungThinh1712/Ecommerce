using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.Ignore(product => product.DomainEvents);
        builder.Property(product => product.Name).HasMaxLength(Product.MaxNameLength).IsRequired();
        builder.Property(product => product.Slug).HasConversion(slug => slug.Value, value => new Slug(value)).HasMaxLength(Slug.MaxLength).IsRequired();
        builder.Property(product => product.Description).HasMaxLength(Product.MaxDescriptionLength);
        builder.Property(product => product.MetadataJson).HasColumnType("json");
        builder.Property(product => product.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(product => product.Version).IsConcurrencyToken();
        builder.Property(product => product.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(product => product.UpdatedAt).HasColumnType("datetime(6)");
        builder.Property(product => product.DeletedAt).HasColumnType("datetime(6)");
        builder.HasIndex(product => product.Slug).IsUnique();
        builder.HasIndex(product => product.CategoryId);
        builder.HasIndex(product => product.Status);
        builder.HasQueryFilter(product => !product.IsDeleted);
        builder.HasOne<Category>().WithMany().HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(product => product.Variants).WithOne().HasForeignKey(variant => variant.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(product => product.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(product => product.Images).WithOne().HasForeignKey(image => image.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(product => product.Images).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(product => product.AttributeValues).WithOne().HasForeignKey(value => value.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(product => product.AttributeValues).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
