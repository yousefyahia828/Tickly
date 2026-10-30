using FluentValidation;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;

namespace Tickly.Api.Common.Behaviors;

internal sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    private static readonly ConcurrentDictionary<Type, Func<Error[], Result>> FailureFactories = new();

    private static readonly MethodInfo GenericFailureMethod = typeof(Result)
        .GetMethods()
        .First(m => m is { Name: nameof(Result.Failure), IsGenericMethod: true } &&
                    m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType == typeof(Error[]));

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next(request, cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var errors = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .Select(f => Error.Validation(f.PropertyName, f.ErrorMessage))
            .ToArray();

        if (errors.Length == 0)
        {
            return await next(request, cancellationToken);
        }

        var failure = GetOrCreateFailure();

        return (TResponse)failure(errors);
    }

    private static Func<Error[], Result> GetOrCreateFailure()
    {
        return FailureFactories.GetOrAdd(typeof(TRequest),
            static _ =>
            {
                if (typeof(TResponse) == typeof(Result))
                {
                    return Result.Failure;
                }

                MethodInfo closedMethod = GenericFailureMethod
                    .MakeGenericMethod(typeof(TResponse).GenericTypeArguments[0]);

                ParameterExpression errorsParam = Expression.Parameter(typeof(Error[]), "errors");

                MethodCallExpression body = Expression.Call(closedMethod, errorsParam);

                return Expression
                    .Lambda<Func<Error[], Result>>(body, errorsParam)
                    .Compile();
            });
    }
}