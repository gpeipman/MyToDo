using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyToDo.Application.Common;
using SimpleCQRS;

namespace MyToDo.Application.Cqrs;

/// <summary>Runs every registered validator for the request type before the handler executes.</summary>
internal sealed class ValidationPipeline<TRequest, TResponse>(IServiceProvider services)
    : IPipelineHandler<TRequest, TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, Func<Task<TResponse>> next, CancellationToken cancellationToken)
    {
        await ValidateAsync(request!, cancellationToken);
        return await next();
    }

    private async Task ValidateAsync(object request, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(request.GetType());
        var failures = new List<string>();
        foreach (var validator in services.GetServices(validatorType))
        {
            if (validator is not IValidator nonGeneric) continue;
            var result = await nonGeneric.ValidateAsync(new ValidationContext<object>(request), cancellationToken);
            if (!result.IsValid) failures.AddRange(result.Errors.Select(e => e.ErrorMessage));
        }

        if (failures.Count > 0)
            throw new BadRequestException(string.Join(" ", failures.Distinct()));
    }
}
