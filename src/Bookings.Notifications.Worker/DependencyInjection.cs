using Bookings.Contracts;
using MassTransit;
using Npgsql;

namespace Bookings.Notifications.Worker;

public static class DependencyInjection
{
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Notifications")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'Notifications'.");
        services.AddSingleton(NpgsqlDataSource.Create(connectionString));
        services.AddSingleton<NotificationStore>();
        services.AddHostedService<NotificationInitialization>();
        services.AddMassTransit(bus =>
        {
            bus.AddConsumer<BookingConfirmedConsumer>();
            bus.AddConsumer<BookingCancelledConsumer>();
            bus.UsingRabbitMq((context, rabbit) =>
            {
                rabbit.Host(new Uri(configuration["RabbitMQ:Host"] ?? "amqp://localhost:5672/"), cfg =>
                {
                    cfg.Username(configuration["RabbitMQ:Username"] ?? "bookings");
                    cfg.Password(configuration["RabbitMQ:Password"] ?? "788e028c684c91dd217251e755cc969cac24f975cb71a255");
                });
                rabbit.Message<BookingConfirmedV1>(x => x.SetEntityName(BookingMessagingTopology.ConfirmedExchange));
                rabbit.Message<BookingCancelledV1>(x => x.SetEntityName(BookingMessagingTopology.CancelledExchange));
                rabbit.Publish<BookingConfirmedV1>(x => x.ExchangeType = "direct");
                rabbit.Publish<BookingCancelledV1>(x => x.ExchangeType = "direct");
                rabbit.ReceiveEndpoint(BookingMessagingTopology.NotificationsQueue, endpoint =>
                {
                    endpoint.ConfigureConsumeTopology = false;
                    endpoint.Bind(BookingMessagingTopology.ConfirmedExchange, binding =>
                    {
                        binding.ExchangeType = "direct";
                        binding.RoutingKey = BookingMessagingTopology.ConfirmedRoutingKey;
                    });
                    endpoint.Bind(BookingMessagingTopology.CancelledExchange, binding =>
                    {
                        binding.ExchangeType = "direct";
                        binding.RoutingKey = BookingMessagingTopology.CancelledRoutingKey;
                    });
                    endpoint.ConfigureConsumer<BookingConfirmedConsumer>(context);
                    endpoint.ConfigureConsumer<BookingCancelledConsumer>(context);
                });
            });
        });
        return services;
    }
}
