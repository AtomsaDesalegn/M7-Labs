using FluentValidation;
using MediatR;

namespace TmsApi.Application.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        // If there are no validators, just move to the next step
        if (!validators.Any())
            return await next(ct);

        // Run validation against the request
        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(f => f is not null)
            .ToList();

        // If failures exist, throw the ValidationException
        if (failures.Count > 0)
            throw new ValidationException(failures);

        // Otherwise, continue the pipeline
        return await next(ct);
    }
}