using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttemptSummaryView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE VIEW v_attempt_summary AS
                SELECT
                    a.attempt_id,
                    a.quiz_id,
                    q.title AS quiz_title,
                    q.status AS quiz_status,
                    q.teacher_id,
                    a.student_id,
                    u.username AS student_username,
                    u.full_name AS student_full_name,
                    a.status,
                    a.correct_count,
                    a.total_count,
                    a.score_pct,
                    a.submitted_at,
                    a.graded_at
                FROM attempts a
                INNER JOIN quizzes q ON q.quiz_id = a.quiz_id
                INNER JOIN users u ON u.user_id = a.student_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS v_attempt_summary;");
        }
    }
}
