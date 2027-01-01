using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Configurations;

public sealed class ChoiceConfiguration : IEntityTypeConfiguration<Choice>
{
    public void Configure(EntityTypeBuilder<Choice> builder)
    {
        builder.ToTable("choices", table =>
        {
            table.HasCheckConstraint("ck_choices_label_allowed", "label IN ('A', 'B', 'C', 'D')");
            table.HasCheckConstraint("ck_choices_text_trimmed", "length(trim(choice_text)) >= 1");
            table.HasCheckConstraint("ck_choices_is_correct_bool", "is_correct IN (0, 1)");
        });

        builder.HasKey(choice => choice.ChoiceId).HasName("pk_choices");

        builder.Property(choice => choice.ChoiceId)
            .HasColumnName("choice_id")
            .ValueGeneratedOnAdd();

        builder.Property(choice => choice.QuestionId)
            .HasColumnName("question_id")
            .IsRequired();

        builder.Property(choice => choice.Label)
            .HasColumnName("label")
            .HasConversion(
                label => label.ToString(),
                value => Enum.Parse<ChoiceLabel>(value))
            .HasMaxLength(1)
            .IsRequired();

        builder.Property(choice => choice.ChoiceText)
            .HasColumnName("choice_text")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(choice => choice.IsCorrect)
            .HasColumnName("is_correct")
            .IsRequired();

        builder.HasOne(choice => choice.Question)
            .WithMany(question => question.Choices)
            .HasForeignKey(choice => choice.QuestionId)
            .HasConstraintName("fk_choices_question_id_questions")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(choice => new { choice.QuestionId, choice.Label })
            .IsUnique()
            .HasDatabaseName("ux_choices_question_id_label");

        builder.HasIndex(choice => choice.QuestionId)
            .IsUnique()
            .HasFilter("is_correct = 1")
            .HasDatabaseName("idx_one_correct_choice_per_question");
    }
}
