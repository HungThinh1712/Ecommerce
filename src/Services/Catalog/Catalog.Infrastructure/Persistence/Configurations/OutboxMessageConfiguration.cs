using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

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
