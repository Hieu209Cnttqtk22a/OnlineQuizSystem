using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint("ck_users_username_trimmed", "length(trim(username)) >= 3");
            table.HasCheckConstraint("ck_users_role_allowed", "role IN ('Teacher', 'Student')");
        });

        builder.HasKey(user => user.UserId).HasName("pk_users");

        builder.Property(user => user.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedOnAdd();

        builder.Property(user => user.Username)
            .HasColumnName("username")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(user => user.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(user => user.Role)
            .HasColumnName("role")
            .HasConversion(
                role => role.ToString(),
                value => Enum.Parse<UserRole>(value))
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(user => user.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(user => user.Username)
            .IsUnique()
            .HasDatabaseName("ux_users_username");
    }
}
