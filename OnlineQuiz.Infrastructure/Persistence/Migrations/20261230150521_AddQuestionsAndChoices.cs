using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionsAndChoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "questions",
                columns: table => new
                {
                    question_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    quiz_id = table.Column<int>(type: "INTEGER", nullable: false),
                    question_no = table.Column<int>(type: "INTEGER", nullable: false),
                    stem = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_questions", x => x.question_id);
                    table.CheckConstraint("ck_questions_question_no_positive", "question_no >= 1");
                    table.CheckConstraint("ck_questions_stem_trimmed", "length(trim(stem)) >= 1");
                    table.ForeignKey(
                        name: "fk_questions_quiz_id_quizzes",
                        column: x => x.quiz_id,
                        principalTable: "quizzes",
                        principalColumn: "quiz_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "choices",
                columns: table => new
                {
                    choice_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    question_id = table.Column<int>(type: "INTEGER", nullable: false),
                    label = table.Column<string>(type: "TEXT", maxLength: 1, nullable: false),
                    choice_text = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    is_correct = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_choices", x => x.choice_id);
                    table.CheckConstraint("ck_choices_is_correct_bool", "is_correct IN (0, 1)");
                    table.CheckConstraint("ck_choices_label_allowed", "label IN ('A', 'B', 'C', 'D')");
                    table.CheckConstraint("ck_choices_text_trimmed", "length(trim(choice_text)) >= 1");
                    table.ForeignKey(
                        name: "fk_choices_question_id_questions",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "question_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_one_correct_choice_per_question",
                table: "choices",
                column: "question_id",
                unique: true,
                filter: "is_correct = 1");

            migrationBuilder.CreateIndex(
                name: "ux_choices_question_id_label",
                table: "choices",
                columns: new[] { "question_id", "label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_questions_quiz_id_question_no",
                table: "questions",
                columns: new[] { "quiz_id", "question_no" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "choices");

            migrationBuilder.DropTable(
                name: "questions");
        }
    }
}
