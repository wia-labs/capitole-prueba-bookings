using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.Clock;
using Bookings.Contracts;
using Bookings.Infrastructure.Clock;
using Bookings.Infrastructure.Messaging;
using Bookings.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Bookings";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{ConnectionStringName}'.");

        services.AddDbContext<BookingsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<BookingsDbContext>());
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingReadStore, BookingReadStore>();
        services.AddScoped<IDateTimeOffsetProvider, DateTimeOffsetProvider>();
        services.AddScoped<IIntegrationEventSink, IntegrationEventSink>();
        services.AddSingleton<RabbitTopology>();
        services.AddMassTransit(bus => bus.UsingRabbitMq((context, rabbit) =>
        {

            rabbit.Host(new Uri(configuration["RabbitMQ:Host"] ?? "amqp://localhost:5672/"), cfg =>
            {
                cfg.Password(configuration["RabbitMQ:Password"] ?? "guest");
                cfg.Username(configuration["RabbitMQ:Username"] ?? "bookings");


            });

            rabbit.Message<BookingConfirmedV1>(x => x.SetEntityName(BookingMessagingTopology.ConfirmedExchange));
            rabbit.Message<BookingCancelledV1>(x => x.SetEntityName(BookingMessagingTopology.CancelledExchange));
            rabbit.Publish<BookingConfirmedV1>(x => x.ExchangeType = "direct");
            rabbit.Publish<BookingCancelledV1>(x => x.ExchangeType = "direct");
        }));
        services.AddHostedService<OutboxPublisher>();

        services.AddHealthChecks()
            .AddDbContextCheck<BookingsDbContext>("database")
            .AddCheck<RabbitHealthCheck>("rabbitmq", timeout: TimeSpan.FromSeconds(5));

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }
}
