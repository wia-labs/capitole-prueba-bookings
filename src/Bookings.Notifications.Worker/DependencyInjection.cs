using Bookings.Contracts;
using MassTransit;
using MassTransit.RabbitMqTransport.Topology;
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
                rabbit.SendTopology.ErrorQueueNameFormatter = new DlqNameFormatter();
                // La DLQ no hereda los argumentos de dead-letter de la cola principal: debe coincidir con la declarada en RabbitTopology.
                rabbit.SendTopology.ConfigureErrorSettings = settings => ((RabbitMqErrorSettings)settings).QueueArguments.Clear();
                rabbit.Message<BookingConfirmedV1>(x => x.SetEntityName(BookingMessagingTopology.ExchangeEvent));
                rabbit.Message<BookingCancelledV1>(x => x.SetEntityName(BookingMessagingTopology.ExchangeEvent));
                rabbit.Publish<BookingConfirmedV1>(x => x.ExchangeType = "topic");
                rabbit.Publish<BookingCancelledV1>(x => x.ExchangeType = "topic");
                rabbit.ReceiveEndpoint(BookingMessagingTopology.NotificationsQueue, endpoint =>
                {
                    endpoint.ConfigureConsumeTopology = false;
                    // Debe coincidir con la cola declarada por RabbitTopology; si no, RabbitMQ rechaza la declaración (PRECONDITION_FAILED).
                    endpoint.SetQueueArgument("x-dead-letter-exchange", BookingMessagingTopology.ExchangeDlx);
                    endpoint.SetQueueArgument("x-dead-letter-routing-key", BookingMessagingTopology.FailedRoutingKey);
                    endpoint.Bind(BookingMessagingTopology.ExchangeEvent, binding =>
                    {
                        binding.ExchangeType = "topic";
                        binding.RoutingKey = BookingMessagingTopology.ConfirmedRoutingKey;
                    });
                    endpoint.Bind(BookingMessagingTopology.ExchangeEvent, binding =>
                    {
                        binding.ExchangeType = "topic";
                        binding.RoutingKey = BookingMessagingTopology.CancelledRoutingKey;
                    });
                    endpoint.ConfigureConsumer<BookingConfirmedConsumer>(context);
                    endpoint.ConfigureConsumer<BookingCancelledConsumer>(context);
                });
            });
        });
        return services;
    }

    // Los mensajes que agotan los reintentos se mueven a la DLQ declarada en la topología, en lugar de <cola>_error.
    private sealed class DlqNameFormatter : IErrorQueueNameFormatter
    {
        public string FormatErrorQueueName(string queueName) => BookingMessagingTopology.Dlq;
    }
}
