using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyToDo.Application.Auth;
using MyToDo.Application.Cqrs;
using MyToDo.Application.Dtos;
using MyToDo.Application.Lists;
using MyToDo.Application.Tasks;
using MyToDo.Application.Validation;
using SimpleCQRS;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_RegistersDispatcherHandlersPipelineAndValidatorsByConvention()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetRequiredService<IDispatcher>());
        Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<RegisterCommand, AuthResponse>)
                                       && d.ImplementationType == typeof(RegisterHandler));
        Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<GetTasksQuery, IReadOnlyList<TaskPayload>>)
                                       && d.ImplementationType == typeof(GetTasksHandler));
        Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<DeleteListCommand, ListPayload>)
                                       && d.ImplementationType == typeof(DeleteListHandler));
        Assert.Contains(services, d => d.ServiceType == typeof(IPipelineHandler<,>));
        Assert.Contains(services, d => d.ServiceType == typeof(IValidator<RegisterCommand>)
                                       && d.ImplementationType == typeof(RegisterCommandValidator));
        Assert.Contains(services, d => d.ServiceType == typeof(IValidator<CreateTaskCommand>)
                                       && d.ImplementationType == typeof(CreateTaskCommandValidator));
    }
}
