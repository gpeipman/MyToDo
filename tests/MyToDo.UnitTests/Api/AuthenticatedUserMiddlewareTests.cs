using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using MyToDo.Api.Middleware;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Domain.Entities;
using MyToDo.UnitTests.TestSupport;
using Moq;
using Xunit;

namespace MyToDo.UnitTests.Api;

public sealed class AuthenticatedUserMiddlewareTests
{
    private sealed class RecordingResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = Stream.Null;
        public bool HasStarted { get; private set; }
        public void OnStarting(Func<object, Task> callback, object state) => callback(state).GetAwaiter().GetResult();
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

    private static readonly DateTime IssuedExpiresAt = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    private static DefaultHttpContext Context(string? sub = null, bool authenticated = true)
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new RecordingResponseFeature());
        if (authenticated)
        {
            var claims = sub is null ? Array.Empty<Claim>() : [new Claim(JwtRegisteredClaimNames.Sub, sub)];
            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
        }
        return context;
    }

    private static (AuthenticatedUserMiddleware Middleware, Mock<ITokenService> Tokens, Task NextCall, Func<bool> WasCalled) Create()
    {
        var called = false;
        var next = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.Issue(It.IsAny<User>())).Returns(new IssuedToken("refreshed-token", IssuedExpiresAt));

        var middleware = new AuthenticatedUserMiddleware(_ =>
        {
            called = true;
            next.SetResult();
            return Task.CompletedTask;
        });

        return (middleware, tokens, next.Task, () => called);
    }

    [Fact]
    public async Task InvokeAsync_AnonymousRequest_PassesThroughWithoutDatabaseOrTokenCheck()
    {
        // Arrange
        var db = TestDb.Create();
        var called = false;
        var tokens = new Mock<ITokenService>(MockBehavior.Strict);
        var middleware = new AuthenticatedUserMiddleware(_ => { called = true; return Task.CompletedTask; });
        var context = Context(authenticated: false);

        // Act
        await middleware.InvokeAsync(context, db.Object, tokens.Object);

        // Assert
        Assert.True(called);
        tokens.VerifyNoOtherCalls();
        Assert.False(context.Response.Headers.ContainsKey("X-Access-Token"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public async Task InvokeAsync_InvalidSubject_ThrowsUnauthorizedAndStopsPipeline(string? sub)
    {
        // Arrange
        var db = TestDb.Create();
        var (middleware, tokens, _, wasCalled) = Create();
        var context = Context(sub);

        // Act & Assert
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            middleware.InvokeAsync(context, db.Object, tokens.Object));

        Assert.Equal(401, error.StatusCode);
        Assert.False(wasCalled());
        tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never());
        Assert.False(context.Response.Headers.ContainsKey("X-Access-Token"));
    }

    [Fact]
    public async Task InvokeAsync_UserMissingInDatabase_ThrowsUnauthorizedAndStopsPipeline()
    {
        // Arrange
        var db = TestDb.Create(users: [TestData.User()]);
        var (middleware, tokens, _, wasCalled) = Create();
        var context = Context(Guid.NewGuid().ToString());

        // Act & Assert
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            middleware.InvokeAsync(context, db.Object, tokens.Object));

        Assert.Equal(401, error.StatusCode);
        Assert.False(wasCalled());
        tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never());
        Assert.False(context.Response.Headers.ContainsKey("X-Access-Token"));
    }

    [Fact]
    public async Task InvokeAsync_ExistingUser_PassesThroughAndSetsSlidingTokenHeaders()
    {
        // Arrange
        var user = TestData.User();
        var db = TestDb.Create(users: [user]);
        var (middleware, tokens, next, _) = Create();
        var context = Context(user.Id.ToString());

        // Act
        await middleware.InvokeAsync(context, db.Object, tokens.Object);

        // Assert
        await next;
        tokens.Verify(t => t.Issue(user), Times.Once());
        Assert.Equal("refreshed-token", context.Response.Headers["X-Access-Token"].ToString());
        Assert.Equal(IssuedExpiresAt.ToString("O"), context.Response.Headers["X-Access-Token-Expires-At"].ToString());
    }
}
