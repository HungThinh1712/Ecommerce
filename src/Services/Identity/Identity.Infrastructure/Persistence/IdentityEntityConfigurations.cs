using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence;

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
