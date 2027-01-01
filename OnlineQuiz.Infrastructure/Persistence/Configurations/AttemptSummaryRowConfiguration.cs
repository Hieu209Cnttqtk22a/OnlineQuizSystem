using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Views;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class AttemptSummaryRowConfiguration : IEntityTypeConfiguration<AttemptSummaryRow>
{
    public void Configure(EntityTypeBuilder<AttemptSummaryRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("v_attempt_summary");

        builder.Property(row => row.AttemptId).HasColumnName("attempt_id");
        builder.Property(row => row.QuizId).HasColumnName("quiz_id");
        builder.Property(row => row.QuizTitle).HasColumnName("quiz_title");

        builder.Property(row => row.QuizStatus)
            .HasColumnName("quiz_status")
            .HasConversion(
                status => status.ToString(),
                value => Enum.Parse<QuizStatus>(value));

        builder.Property(row => row.TeacherId).HasColumnName("teacher_id");
        builder.Property(row => row.StudentId).HasColumnName("student_id");
        builder.Property(row => row.StudentUsername).HasColumnName("student_username");
        builder.Property(row => row.StudentFullName).HasColumnName("student_full_name");

        builder.Property(row => row.Status)
            .HasColumnName("status")
            .HasConversion(
                status => ToDatabaseValue(status),
                value => FromDatabaseValue(value));

        builder.Property(row => row.CorrectCount).HasColumnName("correct_count");
        builder.Property(row => row.TotalCount).HasColumnName("total_count");
        builder.Property(row => row.ScorePct).HasColumnName("score_pct").HasColumnType("NUMERIC");
        builder.Property(row => row.SubmittedAtUtc).HasColumnName("submitted_at");
        builder.Property(row => row.GradedAtUtc).HasColumnName("graded_at");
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
