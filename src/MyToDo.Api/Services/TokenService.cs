using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MyToDo.Application.Abstractions;
using MyToDo.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;

namespace MyToDo.Api.Services;

public sealed class TokenService(JwtSettings settings) : ITokenService
{
    public IssuedToken Issue(User user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(settings.ExpiryMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("displayName", user.DisplayName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
            SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(settings.Issuer, settings.Audience, claims, now, expires, credentials);
        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}
