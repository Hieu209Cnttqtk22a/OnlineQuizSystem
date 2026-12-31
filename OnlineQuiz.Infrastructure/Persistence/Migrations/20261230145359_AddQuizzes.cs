using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineQuiz.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizzes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "quizzes",
                columns: table => new
                {
                    quiz_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    teacher_id = table.Column<int>(type: "INTEGER", nullable: false),
                    title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false, defaultValue: "Draft"),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    published_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_quizzes", x => x.quiz_id);
                    table.CheckConstraint("ck_quizzes_status_allowed", "status IN ('Draft', 'Published')");
                    table.CheckConstraint("ck_quizzes_title_trimmed", "length(trim(title)) >= 1");
                    table.ForeignKey(
                        name: "fk_quizzes_teacher_id_users",
                        column: x => x.teacher_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_quizzes_status",
                table: "quizzes",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_quizzes_teacher_id",
                table: "quizzes",
                column: "teacher_id");

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_teacher_role_only
                BEFORE INSERT ON quizzes
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM users
                    WHERE user_id = NEW.teacher_id
                      AND role <> 'Teacher'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'AUTHZ_DENIED: Only Teacher accounts can own quizzes.');
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_quiz_teacher_role_only_update
                BEFORE UPDATE OF teacher_id ON quizzes
                FOR EACH ROW
                WHEN EXISTS (
                    SELECT 1
                    FROM users
                    WHERE user_id = NEW.teacher_id
                      AND role <> 'Teacher'
                )
                BEGIN
                    SELECT RAISE(ABORT, 'AUTHZ_DENIED: Only Teacher accounts can own quizzes.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_teacher_role_only_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_quiz_teacher_role_only;");

            migrationBuilder.DropTable(
                name: "quizzes");
        }
    }
}
