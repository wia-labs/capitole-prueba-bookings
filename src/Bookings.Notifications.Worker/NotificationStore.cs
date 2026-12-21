using System.Text.Json;
using Npgsql;
using Polly;
using Polly.Retry;

namespace Bookings.Notifications.Worker;

public sealed class NotificationStore(NpgsqlDataSource dataSource, ILogger<NotificationStore> logger)
{
    private static readonly ResiliencePipeline Retry = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions { MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), BackoffType = DelayBackoffType.Exponential })
        .Build();

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            CREATE SCHEMA IF NOT EXISTS notifications;
            CREATE TABLE IF NOT EXISTS notifications.notifications (
                event_id uuid PRIMARY KEY,
                booking_id uuid NOT NULL,
                event_type text NOT NULL,
                correlation_id text NOT NULL,
                payload jsonb NOT NULL,
                recorded_at_utc timestamp with time zone NOT NULL DEFAULT now()
            );
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RecordAsync<T>(Guid eventId, Guid bookingId, string correlationId, T message, CancellationToken cancellationToken)
    {
        var inserted = await Retry.ExecuteAsync(async token =>
        {
            await using var command = dataSource.CreateCommand("""
                INSERT INTO notifications.notifications (event_id, booking_id, event_type, correlation_id, payload)
                VALUES (@eventId, @bookingId, @eventType, @correlationId, @payload::jsonb)
                ON CONFLICT (event_id) DO NOTHING;
                """);
            command.Parameters.AddWithValue("eventId", eventId);
            command.Parameters.AddWithValue("bookingId", bookingId);
            command.Parameters.AddWithValue("eventType", typeof(T).Name);
            command.Parameters.AddWithValue("correlationId", correlationId);
            command.Parameters.AddWithValue("payload", JsonSerializer.Serialize(message));
            return await command.ExecuteNonQueryAsync(token);
        }, cancellationToken);

        if (inserted == 1)
        {
            logger.LogInformation("Notificación registrada: {EventId} {BookingId} {EventType} {CorrelationId}",
                eventId, bookingId, typeof(T).Name, correlationId);
        }
    }
}
