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
            Uri = new Uri(configuration["RabbitMQ:Host"] ?? String.Empty),
            UserName = configuration["RabbitMQ:Username"] ?? String.Empty,
            Password = configuration["RabbitMQ:Password"] ?? String.Empty
        };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(BookingMessagingTopology.ExchangeEvent, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(BookingMessagingTopology.ExchangeDlx, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(BookingMessagingTopology.Dlq, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);

        await channel.QueueBindAsync(BookingMessagingTopology.Dlq, BookingMessagingTopology.ExchangeDlx, BookingMessagingTopology.FailedRoutingKey, cancellationToken: cancellationToken);

        var arguments = new Dictionary<string, object>
        {
            { "x-dead-letter-exchange", BookingMessagingTopology.ExchangeDlx },
            { "x-dead-letter-routing-key", BookingMessagingTopology.FailedRoutingKey }
        };

        await channel.QueueDeclareAsync(BookingMessagingTopology.NotificationsQueue, durable: true, exclusive: false, autoDelete: false, arguments: arguments, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(BookingMessagingTopology.NotificationsQueue, BookingMessagingTopology.ExchangeEvent, BookingMessagingTopology.ConfirmedRoutingKey, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(BookingMessagingTopology.NotificationsQueue, BookingMessagingTopology.ExchangeEvent, BookingMessagingTopology.CancelledRoutingKey, cancellationToken: cancellationToken);
    }
}
