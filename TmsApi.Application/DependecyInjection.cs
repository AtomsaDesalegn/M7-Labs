using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using TmsApi.Application.Behaviors;

namespace TmsApi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // 1. Register MediatR (Scans current Application assembly for all Handlers)
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // 2. Register FluentValidation Validators (Scans current Application assembly)
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // 3. Register Pipeline Behaviors
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}