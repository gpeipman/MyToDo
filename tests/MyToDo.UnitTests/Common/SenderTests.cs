using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class SenderTests
{
    private sealed record PingRequest(string Value) : IRequest<string>;

    private sealed class PingHandler : IRequestHandler<PingRequest, string>
    {
        public int Calls { get; private set; }
        public CancellationToken LastToken { get; private set; }

        public Task<string> Handle(PingRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            LastToken = cancellationToken;
            return Task.FromResult("pong:" + request.Value);
        }
    }

    private sealed class FailingValidator : AbstractValidator<PingRequest>
    {
        public FailingValidator(string message) =>
            RuleFor(x => x.Value).Must(_ => false).WithMessage(message);
    }

    private static (ISender Sender, PingHandler Handler) Create(params IValidator<PingRequest>[] validators)
    {
        var services = new ServiceCollection();
        services.AddApplication();
        var handler = new PingHandler();
        services.AddSingleton<IRequestHandler<PingRequest, string>>(handler);
        foreach (var validator in validators) services.AddSingleton<IValidator<PingRequest>>(validator);
        return (services.BuildServiceProvider().GetRequiredService<ISender>(), handler);
    }

    [Fact]
    public async Task Send_NullRequest_ThrowsArgumentNullException()
    {
        var (sender, _) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => sender.Send<string>(null!));
    }

    [Fact]
    public async Task Send_InvokesHandler_WithRequestAndCancellationToken()
    {
        // Arrange
        var (sender, handler) = Create();
        using var cts = new CancellationTokenSource();

        // Act
        var result = await sender.Send(new PingRequest("hello"), cts.Token);

        // Assert
        Assert.Equal("pong:hello", result);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(cts.Token, handler.LastToken);
    }

    [Fact]
    public async Task Send_ValidationFailure_ThrowsBadRequest_AndDoesNotInvokeHandler()
    {
        // Arrange
        var (sender, handler) = Create(new FailingValidator("first error"), new FailingValidator("second error"));

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            sender.Send(new PingRequest("hello")));

        Assert.Equal(400, error.StatusCode);
        Assert.Equal("first error second error", error.Message);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Send_DeduplicatesValidationMessages()
    {
        var (sender, _) = Create(new FailingValidator("same"), new FailingValidator("same"));

        var error = await Assert.ThrowsAsync<BadRequestException>(() => sender.Send(new PingRequest("hello")));

        Assert.Equal("same", error.Message);
    }

    [Fact]
    public async Task Send_MissingHandler_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        var sender = services.BuildServiceProvider().GetRequiredService<ISender>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.Send(new PingRequest("hello")));
    }
}
