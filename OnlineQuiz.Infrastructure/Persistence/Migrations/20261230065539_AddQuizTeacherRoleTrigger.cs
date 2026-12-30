using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizTeacherRoleTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"CREATE TRIGGER trg_quiz_teacher_role_only
BEFORE INSERT ON quizzes
FOR EACH ROW
WHEN EXISTS (SELECT 1 FROM users WHERE user_id = NEW.teacher_id AND role <> 'Teacher')
BEGIN
    SELECT RAISE(ABORT, 'AUTHZ_DENIED');
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_teacher_role_only;");
        }
    }
}
