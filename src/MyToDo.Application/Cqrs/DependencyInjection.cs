using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace MyToDo.Application.Cqrs;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISender, Sender>();

        var assembly = Assembly.GetExecutingAssembly();
        foreach (var implementation in assembly.GetTypes()
                     .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition))
        {
            foreach (var contract in implementation.GetInterfaces()
                         .Where(i => i.IsGenericType &&
                                     (i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>) ||
                                      i.GetGenericTypeDefinition() == typeof(IValidator<>))))
            {
                services.AddTransient(contract, implementation);
            }
        }

        return services;
    }
}
