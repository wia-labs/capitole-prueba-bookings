using System.Diagnostics;
using System.Text.Json;
using Bookings.Contracts;
using Bookings.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace Bookings.Infrastructure.Messaging;

public sealed class OutboxPublisher(IServiceScopeFactory scopeFactory, RabbitTopology topology, ILogger<OutboxPublisher> logger) : BackgroundService
{
    private static readonly ResiliencePipeline Retry = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions { MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), BackoffType = DelayBackoffType.Exponential })
        .Build();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
                await using var transaction = await db.Database.BeginTransactionAsync(stoppingToken);
                var message = await db.OutboxMessages.FromSqlRaw("SELECT * FROM \"OutboxMessages\" WHERE \"ProcessedAtUtc\" IS NULL ORDER BY \"OccurredAtUtc\", \"Id\" LIMIT 1 FOR UPDATE SKIP LOCKED")
                    .SingleOrDefaultAsync(stoppingToken);
                if (message is null)
                {
                    await transaction.CommitAsync(stoppingToken);
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                // El publicador corre fuera de la petición: se restaura su traza para que el span de MassTransit cuelgue de ella.
                ActivityContext.TryParse(message.TraceParent, null, out var parentContext);
                using var activity = MessagingTelemetry.OutboxSource.StartActivity(
                    "outbox publish", ActivityKind.Producer, parentContext);
                activity?.SetTag("messaging.message.type", message.Type);
                activity?.SetTag("outbox.message_id", message.Id);

                await Retry.ExecuteAsync(async token =>
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(10));
                    try
                    {
                        await topology.EnsureAsync(timeout.Token);
                        await PublishAsync(publisher, message, timeout.Token);
                    }
                    catch (OperationCanceledException ex) when (!token.IsCancellationRequested)
                    {
                        throw new TimeoutException("Tiempo de publicación agotado.", ex);
                    }
                }, stoppingToken);
                message.ProcessedAtUtc = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(stoppingToken);
                await transaction.CommitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al publicar la outbox; se reintentará.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private static async Task PublishAsync(IPublishEndpoint publisher, OutboxMessage message, CancellationToken stoppingToken)
    {
        switch (message.Type)
        {
            case nameof(BookingConfirmedV1):
                var confirmed = JsonSerializer.Deserialize<BookingConfirmedV1>(message.Payload) ?? throw new InvalidOperationException("Mensaje confirmado inválido.");
                await publisher.Publish(confirmed, context => { context.MessageId = confirmed.EventId; context.SetRoutingKey(BookingMessagingTopology.ConfirmedRoutingKey); }, stoppingToken);
                break;
            case nameof(BookingCancelledV1):
                var cancelled = JsonSerializer.Deserialize<BookingCancelledV1>(message.Payload) ?? throw new InvalidOperationException("Mensaje cancelado inválido.");
                await publisher.Publish(cancelled, context => { context.MessageId = cancelled.EventId; context.SetRoutingKey(BookingMessagingTopology.CancelledRoutingKey); }, stoppingToken);
                break;
            default:
                throw new InvalidOperationException($"Tipo de outbox desconocido: {message.Type}");
        }
    }
}
