using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyToDo.Application.Abstractions;
using MyToDo.Application.Common;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Application.Lists;
using MyToDo.UnitTests.TestSupport;
using SimpleCQRS;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class DispatcherTests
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

    private static (IDispatcher Dispatcher, PingHandler Handler) Create(params IValidator<PingRequest>[] validators)
    {
        var services = new ServiceCollection();
        services.AddApplication();
        var handler = new PingHandler();
        services.AddSingleton<IRequestHandler<PingRequest, string>>(handler);
        foreach (var validator in validators) services.AddSingleton<IValidator<PingRequest>>(validator);
        var provider = services.BuildServiceProvider();
        return (provider.GetRequiredService<IDispatcher>(), handler);
    }

    [Fact]
    public async Task Dispatch_NullRequest_ThrowsArgumentNullException()
    {
        var (dispatcher, _) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => dispatcher.Dispatch<string>(null!));
    }

    [Fact]
    public async Task Dispatch_InvokesHandler_WithRequestAndCancellationToken()
    {
        // Arrange
        var (dispatcher, handler) = Create();
        using var cts = new CancellationTokenSource();

        // Act
        var result = await dispatcher.Dispatch(new PingRequest("hello"), cts.Token);

        // Assert
        Assert.Equal("pong:hello", result);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(cts.Token, handler.LastToken);
    }

    [Fact]
    public async Task Dispatch_ValidationFailure_ThrowsBadRequest_AndDoesNotInvokeHandler()
    {
        // Arrange
        var (dispatcher, handler) = Create(new FailingValidator("first error"), new FailingValidator("second error"));

        // Act & Assert
        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            dispatcher.Dispatch(new PingRequest("hello")));

        Assert.Equal(400, error.StatusCode);
        Assert.Equal("first error second error", error.Message);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Dispatch_DeduplicatesValidationMessages()
    {
        var (dispatcher, _) = Create(new FailingValidator("same"), new FailingValidator("same"));

        var error = await Assert.ThrowsAsync<BadRequestException>(() => dispatcher.Dispatch(new PingRequest("hello")));

        Assert.Equal("same", error.Message);
    }

    [Fact]
    public async Task Dispatch_MissingHandler_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        var dispatcher = services.BuildServiceProvider().GetRequiredService<IDispatcher>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.Dispatch(new PingRequest("hello")));
    }

    [Fact]
    public async Task Dispatch_CancelledToken_ThrowsOperationCanceledException_AndDoesNotInvokeHandler()
    {
        var (dispatcher, handler) = Create();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            dispatcher.Dispatch(new PingRequest("hello"), cts.Token));

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Dispatch_DiscoveredApplicationCommand_RunsRegisteredValidator()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(TestDb.Create().Object);
        services.AddSingleton<ICurrentUserService>(new FakeCurrentUser(Guid.NewGuid()));
        var dispatcher = services.BuildServiceProvider().GetRequiredService<IDispatcher>();

        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            dispatcher.Dispatch(new CreateListCommand(new CreateListRequest("", null))));

        Assert.Equal("A list name is required.", error.Message);
    }

    [Fact]
    public async Task Dispatch_DiscoveredApplicationQuery_InvokesHandler()
    {
        var ownerId = Guid.NewGuid();
        var list = TestData.List(ownerId, name: "Tasks");
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(TestDb.Create(lists: [list]).Object);
        services.AddSingleton<ICurrentUserService>(new FakeCurrentUser(ownerId));
        var dispatcher = services.BuildServiceProvider().GetRequiredService<IDispatcher>();

        var result = await dispatcher.Dispatch(new GetListsQuery());

        Assert.Equal([list.Id.ToString()], result.Select(l => l.Id));
    }
}
