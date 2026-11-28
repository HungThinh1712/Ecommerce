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
