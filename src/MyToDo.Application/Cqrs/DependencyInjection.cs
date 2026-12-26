using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SimpleCQRS;

namespace MyToDo.Application.Cqrs;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddDispatcher([assembly]);
        services.AddScoped(typeof(IPipelineHandler<,>), typeof(ValidationPipeline<,>));

        foreach (var implementation in assembly.GetTypes()
                     .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition))
        {
            foreach (var contract in implementation.GetInterfaces()
                         .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>)))
            {
                services.AddTransient(contract, implementation);
            }
        }

        return services;
    }
}
