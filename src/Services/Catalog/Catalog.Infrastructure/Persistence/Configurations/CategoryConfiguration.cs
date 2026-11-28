using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Ignore(category => category.DomainEvents);
        builder.Property(category => category.Name).HasMaxLength(Category.MaxNameLength).IsRequired();
        builder.Property(category => category.Slug).HasConversion(slug => slug.Value, value => new Slug(value)).HasMaxLength(Slug.MaxLength).IsRequired();
        builder.Property(category => category.Description).HasMaxLength(Category.MaxDescriptionLength);
        builder.Property(category => category.Version).IsConcurrencyToken();
        builder.Property(category => category.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(category => category.UpdatedAt).HasColumnType("datetime(6)");
        builder.Property(category => category.DeletedAt).HasColumnType("datetime(6)");
        builder.HasIndex(category => category.Slug).IsUnique();
        builder.HasIndex(category => category.ParentCategoryId);
        builder.HasQueryFilter(category => !category.IsDeleted);
        builder.HasOne<Category>().WithMany().HasForeignKey(category => category.ParentCategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
