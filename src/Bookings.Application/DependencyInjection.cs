using Bookings.Application.Behaviors;
using FluentValidation;
using Bookings.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMessaging(assembly);
        // El orden define el pipeline: logging > validación > transacción (commit) > handler.
        services.AddPipelineBehavior(typeof(LoggingBehavior<,>));
        services.AddPipelineBehavior(typeof(ValidationBehavior<,>));
        services.AddPipelineBehavior(typeof(TransactionBehavior<,>));
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<BookingDomainEventHandler>();

        return services;
    }
}
