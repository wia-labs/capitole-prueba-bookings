namespace Bookings.Contracts;

public sealed record BookingConfirmedV1(
    Guid EventId, DateTimeOffset OccurredAtUtc, string CorrelationId, Guid BookingId,
    string ResourceId, DateTimeOffset Start, DateTimeOffset End, string CustomerEmail);

public sealed record BookingCancelledV1(
    Guid EventId, DateTimeOffset OccurredAtUtc, string CorrelationId, Guid BookingId,
    string ResourceId, DateTimeOffset Start, DateTimeOffset End, string CustomerEmail, string? Reason);

public static class BookingMessagingTopology
{
    public const string ExchangeEvent = "bookings.events";
    public const string ExchangeDlx = "bookings.dlx";

    // public const string CancelledExchange = "bookings.cancelled.v1";
    public const string ConfirmedRoutingKey = "booking.confirmed.v1";
    public const string CancelledRoutingKey = "booking.cancelled.v1";
    public const string NotificationsQueue = "bookings.all.v1";
    public const string Dlq = "bookings.dlq";
    public const string FailedRoutingKey = "booking.failed";

}
