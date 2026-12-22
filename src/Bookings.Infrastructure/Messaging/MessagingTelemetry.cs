using System.Diagnostics;

namespace Bookings.Infrastructure.Messaging;

public static class MessagingTelemetry
{
    public const string OutboxSourceName = "Bookings.Outbox";
    public const string MassTransitSourceName = "MassTransit";

    public static readonly ActivitySource OutboxSource = new(OutboxSourceName);
}
