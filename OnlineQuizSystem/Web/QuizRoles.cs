using Microsoft.AspNetCore.Authentication.Cookies;

namespace OnlineQuizSystem.Web;

public static class QuizRoles
{
    public const string Teacher = "Teacher";
    public const string Student = "Student";

    public const string TeacherOnlyPolicy = "TeacherOnly";
    public const string StudentOnlyPolicy = "StudentOnly";
}

public static class QuizAuthDefaults
{
    public const string CookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string CookieName = "OnlineQuiz.Auth";
    public const string LoginPath = "/Account/Login";
    public const string AccessDeniedPath = "/Account/AccessDenied";
    public const string TeacherHomePath = "/Teacher/Quizzes";
    public const string StudentHomePath = "/Student/Quizzes";

    public static readonly TimeSpan CookieLifetime = TimeSpan.FromHours(2);
}
