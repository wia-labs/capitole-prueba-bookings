using Bookings.Contracts;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace Bookings.Infrastructure.Messaging;

public sealed class RabbitTopology(IConfiguration configuration)
{
    public async Task EnsureAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(configuration["RabbitMQ:Host"] ?? "amqp://localhost:5672/"),
            UserName = configuration["RabbitMQ:Username"] ?? "bookings",
            Password = configuration["RabbitMQ:Password"] ?? "788e028c684c91dd217251e755cc969cac24f975cb71a255"
        };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(BookingMessagingTopology.ConfirmedExchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(BookingMessagingTopology.CancelledExchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(BookingMessagingTopology.NotificationsQueue, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(BookingMessagingTopology.NotificationsQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(BookingMessagingTopology.NotificationsQueue, BookingMessagingTopology.NotificationsQueue, "", cancellationToken: cancellationToken);
        await channel.ExchangeBindAsync(BookingMessagingTopology.NotificationsQueue, BookingMessagingTopology.ConfirmedExchange, BookingMessagingTopology.ConfirmedRoutingKey, cancellationToken: cancellationToken);
        await channel.ExchangeBindAsync(BookingMessagingTopology.NotificationsQueue, BookingMessagingTopology.CancelledExchange, BookingMessagingTopology.CancelledRoutingKey, cancellationToken: cancellationToken);
    }
}
