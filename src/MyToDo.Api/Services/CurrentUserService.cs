using System.Security.Claims;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;

namespace MyToDo.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public bool IsAuthenticated
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            return principal?.Identity?.IsAuthenticated == true &&
                   Guid.TryParse(principal.FindFirstValue("sub"), out _);
        }
    }

    public Guid UserId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated == true &&
                Guid.TryParse(principal.FindFirstValue("sub"), out var id)) return id;
            throw new UnauthorizedAppException();
        }
    }
}
