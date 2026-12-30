using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.ToTable("attempts", table =>
        {
            table.HasCheckConstraint("ck_attempts_status_allowed", "status IN ('In Progress', 'Submitted', 'Graded')");
            table.HasCheckConstraint("ck_attempts_correct_count_non_negative", "correct_count IS NULL OR correct_count >= 0");
            table.HasCheckConstraint("ck_attempts_total_count_positive", "total_count IS NULL OR total_count >= 1");
            table.HasCheckConstraint("ck_attempts_correct_lte_total", "correct_count IS NULL OR total_count IS NULL OR correct_count <= total_count");
            table.HasCheckConstraint("ck_attempts_score_pct_range", "score_pct IS NULL OR (score_pct >= 0 AND score_pct <= 100)");
        });

        builder.HasKey(attempt => attempt.AttemptId).HasName("pk_attempts");

        builder.Property(attempt => attempt.AttemptId)
            .HasColumnName("attempt_id")
            .ValueGeneratedOnAdd();

        builder.Property(attempt => attempt.QuizId)
            .HasColumnName("quiz_id")
            .IsRequired();

        builder.Property(attempt => attempt.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(attempt => attempt.Status)
            .HasColumnName("status")
            .HasConversion(
                status => ToDatabaseValue(status),
                value => FromDatabaseValue(value))
            .HasMaxLength(16)
            .HasDefaultValue(AttemptStatus.InProgress)
            .HasSentinel((AttemptStatus)0)
            .IsRequired();

        builder.Property(attempt => attempt.CorrectCount)
            .HasColumnName("correct_count")
            .IsRequired(false);

        builder.Property(attempt => attempt.TotalCount)
            .HasColumnName("total_count")
            .IsRequired(false);

        builder.Property(attempt => attempt.ScorePct)
            .HasColumnName("score_pct")
            .HasColumnType("NUMERIC")
            .IsRequired(false);

        builder.Property(attempt => attempt.StartedAtUtc)
            .HasColumnName("started_at")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(attempt => attempt.SubmittedAtUtc)
            .HasColumnName("submitted_at")
            .IsRequired(false);

        builder.Property(attempt => attempt.GradedAtUtc)
            .HasColumnName("graded_at")
            .IsRequired(false);

        builder.HasOne(attempt => attempt.Quiz)
            .WithMany()
            .HasForeignKey(attempt => attempt.QuizId)
            .HasConstraintName("fk_attempts_quiz_id_quizzes")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(attempt => attempt.Student)
            .WithMany()
            .HasForeignKey(attempt => attempt.StudentId)
            .HasConstraintName("fk_attempts_student_id_users")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(attempt => attempt.Answers)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(attempt => new { attempt.QuizId, attempt.StudentId })
            .IsUnique()
            .HasFilter("status = 'In Progress'")
            .HasDatabaseName("idx_one_in_progress_attempt_per_student_quiz");

        builder.HasIndex(attempt => attempt.StudentId)
            .HasDatabaseName("ix_attempts_student_id");

        builder.HasIndex(attempt => attempt.QuizId)
            .HasDatabaseName("ix_attempts_quiz_id");
    }

    private static string ToDatabaseValue(AttemptStatus status) => status switch
    {
        AttemptStatus.InProgress => "In Progress",
        AttemptStatus.Submitted => "Submitted",
        AttemptStatus.Graded => "Graded",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported AttemptStatus.")
    };

    private static AttemptStatus FromDatabaseValue(string value) => value switch
    {
        "In Progress" => AttemptStatus.InProgress,
        "Submitted" => AttemptStatus.Submitted,
        "Graded" => AttemptStatus.Graded,
        _ => throw new InvalidOperationException($"Unknown attempt status '{value}'.")
    };
}
