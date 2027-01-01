using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGradedAttemptImmutabilityTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_lock_graded_update
                BEFORE UPDATE ON attempts
                FOR EACH ROW
                WHEN OLD.status = 'Graded' AND NEW.status = 'Graded'
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Graded attempt scores, counts, and timestamps are immutable.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_attempt_lock_graded_delete
                BEFORE DELETE ON attempts
                FOR EACH ROW
                WHEN OLD.status = 'Graded'
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Graded attempt cannot be deleted.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_answer_lock_non_in_progress_insert
                BEFORE INSERT ON answers
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM attempts
                    WHERE attempt_id = NEW.attempt_id
                      AND status <> 'In Progress'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot insert answers for a Submitted or Graded attempt.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_answer_lock_non_in_progress_update
                BEFORE UPDATE ON answers
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM attempts
                    WHERE attempt_id IN (OLD.attempt_id, NEW.attempt_id)
                      AND status <> 'In Progress'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot modify answers of a Submitted or Graded attempt.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_answer_lock_non_in_progress_delete
                BEFORE DELETE ON answers
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM attempts
                    WHERE attempt_id = OLD.attempt_id
                      AND status <> 'In Progress'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'LOCK_VIOLATION: Cannot delete answers of a Submitted or Graded attempt.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_answer_lock_non_in_progress_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_answer_lock_non_in_progress_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_answer_lock_non_in_progress_insert;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_lock_graded_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_attempt_lock_graded_update;");
        }
    }
}
