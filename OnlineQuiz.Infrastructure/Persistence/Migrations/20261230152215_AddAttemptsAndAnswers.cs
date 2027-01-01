using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttemptsAndAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attempts",
                columns: table => new
                {
                    attempt_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    quiz_id = table.Column<int>(type: "INTEGER", nullable: false),
                    student_id = table.Column<int>(type: "INTEGER", nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false, defaultValue: "In Progress"),
                    correct_count = table.Column<int>(type: "INTEGER", nullable: true),
                    total_count = table.Column<int>(type: "INTEGER", nullable: true),
                    score_pct = table.Column<decimal>(type: "NUMERIC", nullable: true),
                    started_at = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    submitted_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    graded_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_attempts", x => x.attempt_id);
                    table.CheckConstraint("ck_attempts_correct_count_non_negative", "correct_count IS NULL OR correct_count >= 0");
                    table.CheckConstraint("ck_attempts_correct_lte_total", "correct_count IS NULL OR total_count IS NULL OR correct_count <= total_count");
                    table.CheckConstraint("ck_attempts_score_pct_range", "score_pct IS NULL OR (score_pct >= 0 AND score_pct <= 100)");
                    table.CheckConstraint("ck_attempts_status_allowed", "status IN ('In Progress', 'Submitted', 'Graded')");
                    table.CheckConstraint("ck_attempts_total_count_positive", "total_count IS NULL OR total_count >= 1");
                    table.ForeignKey(
                        name: "fk_attempts_quiz_id_quizzes",
                        column: x => x.quiz_id,
                        principalTable: "quizzes",
                        principalColumn: "quiz_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_attempts_student_id_users",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "answers",
                columns: table => new
                {
                    answer_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    attempt_id = table.Column<int>(type: "INTEGER", nullable: false),
                    question_id = table.Column<int>(type: "INTEGER", nullable: false),
                    choice_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_answers", x => x.answer_id);
                    table.ForeignKey(
                        name: "fk_answers_attempt_id_attempts",
                        column: x => x.attempt_id,
                        principalTable: "attempts",
                        principalColumn: "attempt_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_answers_choice_id_choices",
                        column: x => x.choice_id,
                        principalTable: "choices",
                        principalColumn: "choice_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_answers_question_id_questions",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "question_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_answers_choice_id",
                table: "answers",
                column: "choice_id");

            migrationBuilder.CreateIndex(
                name: "IX_answers_question_id",
                table: "answers",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ux_answers_attempt_id_question_id",
                table: "answers",
                columns: new[] { "attempt_id", "question_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_one_in_progress_attempt_per_student_quiz",
                table: "attempts",
                columns: new[] { "quiz_id", "student_id" },
                unique: true,
                filter: "status = 'In Progress'");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_quiz_id",
                table: "attempts",
                column: "quiz_id");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_student_id",
                table: "attempts",
                column: "student_id");

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_student_role_only
                BEFORE INSERT ON attempts
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM users
                    WHERE user_id = NEW.student_id
                      AND role <> 'Student'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'AUTHZ_DENIED: Only Student accounts can create quiz attempts.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_student_role_only_update
                BEFORE UPDATE OF student_id ON attempts
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM users
                    WHERE user_id = NEW.student_id
                      AND role <> 'Student'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'AUTHZ_DENIED: Only Student accounts can own quiz attempts.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_published_quiz_only
                BEFORE INSERT ON attempts
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM quizzes
                    WHERE quiz_id = NEW.quiz_id
                      AND status <> 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'STATE_INVALID: Attempts are only allowed for Published quizzes.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_published_quiz_only_update
                BEFORE UPDATE OF quiz_id ON attempts
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM quizzes
                    WHERE quiz_id = NEW.quiz_id
                      AND status <> 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'STATE_INVALID: Attempts must reference a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_prevent_non_in_progress_insert
                BEFORE INSERT ON attempts
                FOR EACH ROW
                WHEN NEW.status <> 'In Progress'
                BEGIN
                    SELECT RAISE(ABORT, 'STATE_INVALID: New attempts must start in In Progress status.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_one_way_status
                BEFORE UPDATE OF status ON attempts
                FOR EACH ROW
                WHEN NOT (
                    (OLD.status = 'In Progress' AND NEW.status IN ('In Progress', 'Submitted'))
                    OR (OLD.status = 'Submitted' AND NEW.status IN ('Submitted', 'Graded'))
                    OR (OLD.status = 'Graded' AND NEW.status = 'Graded')
                )
                BEGIN
                    SELECT RAISE(ABORT, 'STATE_INVALID: Attempt status transitions must follow In Progress -> Submitted -> Graded.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_answer_belongs_to_consistency
                BEFORE INSERT ON answers
                FOR EACH ROW
                WHEN EXISTS (SELECT 1 FROM attempts WHERE attempt_id = NEW.attempt_id)
                  AND EXISTS (SELECT 1 FROM questions WHERE question_id = NEW.question_id)
                  AND EXISTS (SELECT 1 FROM choices WHERE choice_id = NEW.choice_id)
                  AND (
                      NOT EXISTS (
                          SELECT 1
                          FROM attempts a
                          JOIN questions q ON q.quiz_id = a.quiz_id
                          WHERE a.attempt_id = NEW.attempt_id
                            AND q.question_id = NEW.question_id
                      )
                      OR NOT EXISTS (
                          SELECT 1
                          FROM choices c
                          WHERE c.choice_id = NEW.choice_id
                            AND c.question_id = NEW.question_id
                      )
                  )
                BEGIN
                    SELECT RAISE(ABORT, 'CONSISTENCY_VIOLATION: Answer question must belong to Attempt quiz and choice must belong to question.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_answer_belongs_to_consistency_update
                BEFORE UPDATE ON answers
                FOR EACH ROW
                WHEN EXISTS (SELECT 1 FROM attempts WHERE attempt_id = NEW.attempt_id)
                  AND EXISTS (SELECT 1 FROM questions WHERE question_id = NEW.question_id)
                  AND EXISTS (SELECT 1 FROM choices WHERE choice_id = NEW.choice_id)
                  AND (
                      NOT EXISTS (
                          SELECT 1
                          FROM attempts a
                          JOIN questions q ON q.quiz_id = a.quiz_id
                          WHERE a.attempt_id = NEW.attempt_id
                            AND q.question_id = NEW.question_id
                      )
                      OR NOT EXISTS (
                          SELECT 1
                          FROM choices c
                          WHERE c.choice_id = NEW.choice_id
                            AND c.question_id = NEW.question_id
                      )
                  )
                BEGIN
                    SELECT RAISE(ABORT, 'CONSISTENCY_VIOLATION: Answer question must belong to Attempt quiz and choice must belong to question.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_answer_belongs_to_consistency_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_answer_belongs_to_consistency;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_one_way_status;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_prevent_non_in_progress_insert;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_published_quiz_only_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_published_quiz_only;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_student_role_only_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_student_role_only;");

            migrationBuilder.DropTable(
                name: "answers");

            migrationBuilder.DropTable(
                name: "attempts");
        }
    }
}
