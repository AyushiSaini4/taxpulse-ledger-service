using FluentValidation;
using MediatR;
using TaxPulse.Domain.Common;

namespace TaxPulse.Application.Common;

/// <summary>
/// MediatR pipeline behavior that runs all registered FluentValidation
/// validators for a request before the handler executes, short-circuiting
/// with a Result.Failure(Validation) rather than throwing. Only applies to
/// requests whose response type is Result or Result&lt;T&gt;.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators) => _validators = validators;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = _validators
            .Select(v => v.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
            return await next();

        var error = Error.Validation(
            "Request.ValidationFailed",
            string.Join(" | ", failures.Select(f => f.ErrorMessage)));

        var failureResult = CreateFailureResult(error);
        if (failureResult is TResponse typedResult)
            return typedResult;

        // Should be unreachable given ICommand/IQuery always target Result/Result<T>,
        // but fail loudly rather than silently proceeding if a new request shape appears.
        throw new InvalidOperationException(
            $"{typeof(TRequest).Name} must return Result or Result<T> to use ValidationBehavior.");
    }

    private static object CreateFailureResult(Error error)
    {
        var responseType = typeof(TResponse);

        if (responseType == typeof(Result))
            return Result.Failure(error);

        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = responseType.GetGenericArguments()[0];
            var method = typeof(Result)
                .GetMethods()
                .First(m => m.Name == nameof(Result.Failure) && m.IsGenericMethod)
                .MakeGenericMethod(valueType);

            return method.Invoke(null, new object[] { error })!;
        }

        throw new InvalidOperationException($"Unsupported response type {responseType.Name} for ValidationBehavior.");
    }
}
