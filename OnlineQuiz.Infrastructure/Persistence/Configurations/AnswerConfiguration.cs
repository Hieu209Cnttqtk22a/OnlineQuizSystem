using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class AnswerConfiguration : IEntityTypeConfiguration<Answer>
{
    public void Configure(EntityTypeBuilder<Answer> builder)
    {
        builder.ToTable("answers");

        builder.HasKey(answer => answer.AnswerId).HasName("pk_answers");

        builder.Property(answer => answer.AnswerId)
            .HasColumnName("answer_id")
            .ValueGeneratedOnAdd();

        builder.Property(answer => answer.AttemptId)
            .HasColumnName("attempt_id")
            .IsRequired();

        builder.Property(answer => answer.QuestionId)
            .HasColumnName("question_id")
            .IsRequired();

        builder.Property(answer => answer.ChoiceId)
            .HasColumnName("choice_id")
            .IsRequired();

        builder.HasOne(answer => answer.Attempt)
            .WithMany(attempt => attempt.Answers)
            .HasForeignKey(answer => answer.AttemptId)
            .HasConstraintName("fk_answers_attempt_id_attempts")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(answer => answer.Question)
            .WithMany()
            .HasForeignKey(answer => answer.QuestionId)
            .HasConstraintName("fk_answers_question_id_questions")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(answer => answer.Choice)
            .WithMany()
            .HasForeignKey(answer => answer.ChoiceId)
            .HasConstraintName("fk_answers_choice_id_choices")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(answer => new { answer.AttemptId, answer.QuestionId })
            .IsUnique()
            .HasDatabaseName("ux_answers_attempt_id_question_id");
    }
}
