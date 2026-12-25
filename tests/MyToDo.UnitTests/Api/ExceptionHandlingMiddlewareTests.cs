using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging.Abstractions;
using MyToDo.Api.Middleware;
using MyToDo.Application.Common;
using Xunit;

namespace MyToDo.UnitTests.Api;

public sealed class ExceptionHandlingMiddlewareTests
{
    private sealed class StartedResponseFeature(Stream body) : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = body;
        public bool HasStarted => true;
        public void OnStarting(Func<object, Task> callback, object state) { }
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

    private static async Task<(int StatusCode, string? ContentType, string Body)> Invoke(
        Exception exception, bool responseStarted = false)
    {
        var context = new DefaultHttpContext();
        using var body = new MemoryStream();
        if (responseStarted)
            context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature(body));
        context.Response.Body = body;

        var middleware = new ExceptionHandlingMiddleware(_ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        body.Position = 0;
        return (context.Response.StatusCode, context.Response.ContentType, new StreamReader(body).ReadToEnd());
    }

    [Theory]
    [InlineData(typeof(BadRequestException), 400, "bad request")]
    [InlineData(typeof(UnauthorizedAppException), 401, "Authentication is required.")]
    [InlineData(typeof(NotFoundException), 404, "The requested resource was not found.")]
    public async Task InvokeAsync_AppException_WritesStatusCodeAndJsonError(Type exceptionType, int status, string message)
    {
        var exception = (AppException)Activator.CreateInstance(exceptionType, message)!;

        var (code, contentType, body) = await Invoke(exception);

        Assert.Equal(status, code);
        Assert.Equal("application/json", contentType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(message, document.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task InvokeAsync_UnexpectedException_Returns500WithGenericMessage()
    {
        var (code, contentType, body) = await Invoke(new InvalidOperationException("internal secret"));

        Assert.Equal(500, code);
        Assert.Equal("application/json", contentType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("An unexpected error occurred.", document.RootElement.GetProperty("error").GetString());
        Assert.DoesNotContain("internal secret", body);
    }

    [Fact]
    public async Task InvokeAsync_ResponseAlreadyStarted_DoesNotWriteError()
    {
        var (code, _, body) = await Invoke(new NotFoundException(), responseStarted: true);

        Assert.Equal(StatusCodes.Status200OK, code);
        Assert.Empty(body);
    }
}
