using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;

namespace MyToDo.Api.Middleware;

/// <summary>
/// Verifies that the authenticated token still belongs to an existing user and
/// issues the sliding access token for subsequent requests.
/// </summary>
public sealed class AuthenticatedUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAppDbContext db, ITokenService tokens)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var sub = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
            throw new UnauthorizedAppException();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, context.RequestAborted)
                   ?? throw new UnauthorizedAppException();

        var issued = tokens.Issue(user);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Access-Token"] = issued.AccessToken;
            context.Response.Headers["X-Access-Token-Expires-At"] = issued.ExpiresAtUtc.ToString("O");
            return Task.CompletedTask;
        });

        await next(context);
    }
}
