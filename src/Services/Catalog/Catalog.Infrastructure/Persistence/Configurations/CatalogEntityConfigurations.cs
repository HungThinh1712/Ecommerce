using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Identity;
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

public sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages");
        builder.HasKey(image => image.Id);
        builder.Property(image => image.Id).ValueGeneratedNever();
        builder.Property(image => image.Url).HasMaxLength(2048).IsRequired();
        builder.Property(image => image.AltText).HasMaxLength(300);
        builder.HasIndex(image => image.ProductId);
    }
}

public sealed class ProductAttributeValueConfiguration : IEntityTypeConfiguration<ProductAttributeValue>
{
    public void Configure(EntityTypeBuilder<ProductAttributeValue> builder)
    {
        builder.ToTable("ProductAttributeValues");
        builder.HasKey(value => value.Id);
        builder.Property(value => value.Id).ValueGeneratedNever();
        builder.Property(value => value.Value).HasMaxLength(500).IsRequired();
        builder.Property(value => value.JsonMetadata).HasColumnType("json");
        builder.HasIndex(value => new { value.ProductId, value.DefinitionId }).IsUnique();
        builder.HasOne<ProductAttributeDefinition>().WithMany().HasForeignKey(value => value.DefinitionId).OnDelete(DeleteBehavior.Restrict);
    }
}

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

public sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations");
        builder.HasKey(reservation => reservation.Id);
        builder.Property(reservation => reservation.Id).ValueGeneratedNever();
        builder.Ignore(reservation => reservation.DomainEvents);
        builder.Property(reservation => reservation.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(reservation => reservation.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(reservation => reservation.UpdatedAt).HasColumnType("datetime(6)");
        builder.HasIndex(reservation => reservation.VariantId);
        builder.HasOne<ProductVariant>().WithMany().HasForeignKey(reservation => reservation.VariantId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Ignore(user => user.DomainEvents);
        builder.Property(user => user.Email).HasConversion(email => email.Value, value => new EmailAddress(value)).HasMaxLength(EmailAddress.MaxLength).IsRequired();
        builder.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(user => user.DisplayName).HasMaxLength(User.MaxDisplayNameLength).IsRequired();
        builder.Property(user => user.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(user => user.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(user => user.UpdatedAt).HasColumnType("datetime(6)");
        builder.Property(user => user.LockoutEnd).HasColumnType("datetime(6)");
        builder.HasIndex(user => user.Email).IsUnique();
        builder.OwnsMany(user => user.RoleAssignments, role =>
        {
            role.ToTable("UserRoles");
            role.WithOwner().HasForeignKey("UserId");
            role.Property(assignment => assignment.Role).HasConversion<string>().HasMaxLength(32).HasColumnName("Role");
            role.HasKey("UserId", "Role");
        });
        builder.Navigation(user => user.RoleAssignments).HasField("_roles").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.Ignore(token => token.DomainEvents);
        builder.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(token => token.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(token => token.CreatedByIp).HasMaxLength(64);
        builder.Property(token => token.RevokedByIp).HasMaxLength(64);
        builder.Property(token => token.RevocationReason).HasMaxLength(64);
        builder.Property(token => token.CreatedAt).HasColumnType("datetime(6)");
        builder.Property(token => token.ExpiresAt).HasColumnType("datetime(6)");
        builder.Property(token => token.RevokedAt).HasColumnType("datetime(6)");
        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.FamilyId);
        builder.HasIndex(token => token.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).ValueGeneratedNever();
        builder.Property(message => message.Type).HasMaxLength(200).IsRequired();
        builder.Property(message => message.Payload).HasColumnType("json").IsRequired();
        builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(message => message.LastError).HasMaxLength(2000);
        builder.Property(message => message.OccurredAt).HasColumnType("datetime(6)");
        builder.Property(message => message.NextAttemptAt).HasColumnType("datetime(6)");
        builder.Property(message => message.ProcessedAt).HasColumnType("datetime(6)");
        builder.HasIndex(message => message.EventId).IsUnique();
        builder.HasIndex(message => new { message.Status, message.NextAttemptAt });
    }
}
