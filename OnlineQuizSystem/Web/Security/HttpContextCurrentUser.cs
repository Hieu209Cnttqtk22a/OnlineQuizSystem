using System.Security.Claims;
using OnlineQuiz.Application.Abstractions;

namespace OnlineQuizSystem.Web.Security;

public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId
    {
        get
        {
            var raw = Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(raw, out var id) && id > 0 ? id : null;
        }
    }

    public string? Username => Principal?.FindFirst(ClaimTypes.Name)?.Value;

    public string? Role
    {
        get
        {
            var role = Principal?.FindFirst(ClaimTypes.Role)?.Value;
            return role is QuizRoles.Teacher or QuizRoles.Student ? role : null;
        }
    }
}
