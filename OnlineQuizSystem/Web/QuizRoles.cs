using System.Security.Claims;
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
    public const string LogoutPath = "/Account/Logout";
    public const string AccessDeniedPath = "/Account/AccessDenied";
    public const string TeacherHomePath = "/Teacher/Quizzes";
    public const string StudentHomePath = "/Student/Quizzes";
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromHours(2);
}

public static class ClaimsPrincipalExtensions
{
    public static int? GetUserId(this ClaimsPrincipal? principal)
    {
        var raw = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    public static string GetUsername(this ClaimsPrincipal? principal)
    {
        return principal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
    }

    public static string GetDisplayName(this ClaimsPrincipal? principal)
    {
        var fullName = principal?.FindFirstValue("full_name");
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        var username = principal.GetUsername();
        return string.IsNullOrWhiteSpace(username) ? "User" : username;
    }

    public static string GetRole(this ClaimsPrincipal? principal)
    {
        if (principal?.IsInRole(QuizRoles.Teacher) == true)
        {
            return QuizRoles.Teacher;
        }

        if (principal?.IsInRole(QuizRoles.Student) == true)
        {
            return QuizRoles.Student;
        }

        return string.Empty;
    }

    public static bool IsTeacher(this ClaimsPrincipal? principal)
        => principal?.IsInRole(QuizRoles.Teacher) == true;

    public static bool IsStudent(this ClaimsPrincipal? principal)
        => principal?.IsInRole(QuizRoles.Student) == true;

    public static string GetInitials(this ClaimsPrincipal? principal)
    {
        var name = principal.GetDisplayName().Trim();
        if (string.IsNullOrEmpty(name))
        {
            return "U";
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
        }

        return name.Length >= 2
            ? name[..2].ToUpperInvariant()
            : name.ToUpperInvariant();
    }

    public static string GetWorkspaceHomePath(this ClaimsPrincipal? principal)
    {
        if (principal.IsTeacher())
        {
            return QuizAuthDefaults.TeacherHomePath;
        }

        if (principal.IsStudent())
        {
            return QuizAuthDefaults.StudentHomePath;
        }

        return QuizAuthDefaults.LoginPath;
    }
}
