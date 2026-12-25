using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MyToDo.Api.Services;
using MyToDo.Application.Common;
using Xunit;

namespace MyToDo.UnitTests.Api;

public sealed class CurrentUserServiceTests
{
    private static CurrentUserService Create(ClaimsPrincipal? principal = null, bool noHttpContext = false)
    {
        var accessor = new HttpContextAccessor();
        if (!noHttpContext)
        {
            var context = new DefaultHttpContext { User = principal ?? new ClaimsPrincipal() };
            accessor.HttpContext = context;
        }
        return new CurrentUserService(accessor);
    }

    [Fact]
    public void NoHttpContext_IsNotAuthenticated_AndUserIdThrowsUnauthorized()
    {
        var service = Create(noHttpContext: true);

        Assert.False(service.IsAuthenticated);
        var error = Assert.Throws<UnauthorizedAppException>(() => service.UserId);
        Assert.Equal(401, error.StatusCode);
    }

    [Theory]
    [InlineData(false, "sub-valid", false)]
    [InlineData(true, null, false)]
    [InlineData(true, "not-a-guid", false)]
    [InlineData(true, "11111111-1111-1111-1111-111111111111", true)]
    public void IsAuthenticated_AndUserId_RequireAuthenticatedPrincipalWithGuidSub(
        bool authenticated, string? sub, bool expectedAuthenticated)
    {
        var claims = sub is null ? Array.Empty<Claim>() : [new Claim("sub", sub)];
        var identity = authenticated ? new ClaimsIdentity(claims, "Test") : new ClaimsIdentity(claims);
        var service = Create(new ClaimsPrincipal(identity));

        Assert.Equal(expectedAuthenticated, service.IsAuthenticated);
        if (expectedAuthenticated)
            Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), service.UserId);
        else
            Assert.Throws<UnauthorizedAppException>(() => service.UserId);
    }
}
