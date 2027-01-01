using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPublishedQuizTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_prevent_direct_published_insert
                BEFORE INSERT ON quizzes
                FOR EACH ROW
                WHEN NEW.status = 'Published'
                BEGIN
                    SELECT RAISE(ABORT, 'PUBLISH_INVALID: New quizzes must start in Draft status before publishing.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_validate_before_publish
                BEFORE UPDATE OF status ON quizzes
                FOR EACH ROW
                WHEN OLD.status = 'Draft' AND NEW.status = 'Published'
                AND (
                    (SELECT COUNT(*) FROM questions WHERE quiz_id = NEW.quiz_id) < 1
                    OR EXISTS (
                        SELECT 1
                        FROM questions q
                        WHERE q.quiz_id = NEW.quiz_id
                          AND (
                              (SELECT COUNT(*) FROM choices c WHERE c.question_id = q.question_id) <> 4
                              OR (SELECT COUNT(DISTINCT c.label) FROM choices c WHERE c.question_id = q.question_id) <> 4
                              OR (SELECT COUNT(*) FROM choices c WHERE c.question_id = q.question_id AND c.is_correct = 1) <> 1
                          )
                    )
                )
                BEGIN
                    SELECT RAISE(ABORT, 'PUBLISH_INVALID: Quiz must have at least 1 question with 4 distinct choices (A-D) and exactly 1 correct answer.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_prevent_published_mutation
                BEFORE UPDATE ON quizzes
                FOR EACH ROW
                WHEN OLD.status = 'Published'
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Published quiz cannot be modified or reverted to Draft.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_prevent_published_delete
                BEFORE DELETE ON quizzes
                FOR EACH ROW
                WHEN OLD.status = 'Published'
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Published quiz cannot be deleted.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_question_lock_published_insert
                BEFORE INSERT ON questions
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM quizzes
                    WHERE quiz_id = NEW.quiz_id
                      AND status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot insert questions into a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_question_lock_published_update
                BEFORE UPDATE ON questions
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM quizzes
                    WHERE quiz_id IN (OLD.quiz_id, NEW.quiz_id)
                      AND status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot update questions of a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_question_lock_published_delete
                BEFORE DELETE ON questions
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM quizzes
                    WHERE quiz_id = OLD.quiz_id
                      AND status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot delete questions of a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_choice_lock_published_insert
                BEFORE INSERT ON choices
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM questions q
                    JOIN quizzes z ON z.quiz_id = q.quiz_id
                    WHERE q.question_id = NEW.question_id
                      AND z.status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot insert choices into a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_choice_lock_published_update
                BEFORE UPDATE ON choices
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM questions q
                    JOIN quizzes z ON z.quiz_id = q.quiz_id
                    WHERE q.question_id IN (OLD.question_id, NEW.question_id)
                      AND z.status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot update choices of a Published quiz.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_choice_lock_published_delete
                BEFORE DELETE ON choices
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM questions q
                    JOIN quizzes z ON z.quiz_id = q.quiz_id
                    WHERE q.question_id = OLD.question_id
                      AND z.status = 'Published'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot delete choices of a Published quiz.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_choice_lock_published_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_choice_lock_published_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_choice_lock_published_insert;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_question_lock_published_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_question_lock_published_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_question_lock_published_insert;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_prevent_published_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_prevent_published_mutation;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_validate_before_publish;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_prevent_direct_published_insert;");
        }
    }
}
