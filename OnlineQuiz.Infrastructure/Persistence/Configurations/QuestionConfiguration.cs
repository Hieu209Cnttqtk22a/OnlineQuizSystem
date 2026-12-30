using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("questions", table =>
        {
            table.HasCheckConstraint("ck_questions_question_no_positive", "question_no >= 1");
            table.HasCheckConstraint("ck_questions_stem_trimmed", "length(trim(stem)) >= 1");
        });

        builder.HasKey(question => question.QuestionId).HasName("pk_questions");

        builder.Property(question => question.QuestionId)
            .HasColumnName("question_id")
            .ValueGeneratedOnAdd();

        builder.Property(question => question.QuizId)
            .HasColumnName("quiz_id")
            .IsRequired();

        builder.Property(question => question.QuestionNo)
            .HasColumnName("question_no")
            .IsRequired();

        builder.Property(question => question.Stem)
            .HasColumnName("stem")
            .HasMaxLength(2000)
            .IsRequired();

        builder.HasOne(question => question.Quiz)
            .WithMany(quiz => quiz.Questions)
            .HasForeignKey(question => question.QuizId)
            .HasConstraintName("fk_questions_quiz_id_quizzes")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(question => question.Choices)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(question => new { question.QuizId, question.QuestionNo })
            .IsUnique()
            .HasDatabaseName("ux_questions_quiz_id_question_no");
    }
}
