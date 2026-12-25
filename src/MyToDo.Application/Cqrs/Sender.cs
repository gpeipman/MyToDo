using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace MyToDo.Application.Cqrs;

internal sealed class Sender(IServiceProvider services) : ISender
{
    public async Task<TResult> Send<TResult>(IRequest<TResult> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await ValidateAsync(request, cancellationToken);

        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResult));
        var handler = services.GetRequiredService(handlerType);
        var handle = handlerType.GetMethod(nameof(IRequestHandler<IRequest<TResult>, TResult>.Handle))
                     ?? throw new InvalidOperationException($"No Handle method on {handlerType.FullName}");

        var task = (Task<TResult>)handle.Invoke(handler, [request, cancellationToken])!;
        return await task;
    }

    /// <summary>Runs every registered validator for the request type before the handler executes.</summary>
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
            throw new Common.BadRequestException(string.Join(" ", failures.Distinct()));
    }
}
