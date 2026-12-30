using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> builder)
    {
        builder.ToTable("quizzes", table =>
        {
            table.HasCheckConstraint("ck_quizzes_title_trimmed", "length(trim(title)) >= 1");
            table.HasCheckConstraint("ck_quizzes_status_allowed", "status IN ('Draft', 'Published')");
        });

        builder.HasKey(quiz => quiz.QuizId).HasName("pk_quizzes");

        builder.Property(quiz => quiz.QuizId)
            .HasColumnName("quiz_id")
            .ValueGeneratedOnAdd();

        builder.Property(quiz => quiz.TeacherId)
            .HasColumnName("teacher_id")
            .IsRequired();

        builder.Property(quiz => quiz.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(quiz => quiz.Status)
            .HasColumnName("status")
            .HasConversion(
                status => status.ToString(),
                value => Enum.Parse<QuizStatus>(value))
            .HasMaxLength(16)
            .HasDefaultValue(QuizStatus.Draft)
            .HasSentinel((QuizStatus)0)
            .IsRequired();

        builder.Property(quiz => quiz.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(quiz => quiz.PublishedAtUtc)
            .HasColumnName("published_at")
            .IsRequired(false);

        builder.HasOne(quiz => quiz.Teacher)
            .WithMany()
            .HasForeignKey(quiz => quiz.TeacherId)
            .HasConstraintName("fk_quizzes_teacher_id_users")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(quiz => quiz.Questions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(quiz => quiz.TeacherId)
            .HasDatabaseName("ix_quizzes_teacher_id");

        builder.HasIndex(quiz => quiz.Status)
            .HasDatabaseName("ix_quizzes_status");
    }
}
