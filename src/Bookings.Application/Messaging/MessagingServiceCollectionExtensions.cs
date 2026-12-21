using Bookings.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Bookings.Application.Messaging;

public static class MessagingServiceCollectionExtensions
{
    private static readonly Type HandlerInterface = typeof(IRequestHandler<,>);

    /// <summary>Registra el <see cref="ISender"/> y todos los handlers de requests del ensamblado indicado.</summary>
    public static IServiceCollection AddMessaging(this IServiceCollection services, Assembly assembly)
    {
        services.AddScoped<ISender, Sender>();

        var handlers = assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == HandlerInterface)
                .Select(i => (Service: i, Implementation: type)));

        foreach (var (service, implementation) in handlers)
        {
            services.AddScoped(service, implementation);
        }

        return services;
    }

    /// <summary>Añade un behavior genérico abierto. El orden de registro define el orden del pipeline.</summary>
    public static IServiceCollection AddPipelineBehavior(this IServiceCollection services, Type behaviorType) =>
        services.AddScoped(typeof(IPipelineBehavior<,>), behaviorType);
}
