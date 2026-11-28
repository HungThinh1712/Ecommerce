using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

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
