using Bookings.Contracts;
using MassTransit;

namespace Bookings.Notifications.Worker;

public sealed class BookingConfirmedConsumer(NotificationStore store) : IConsumer<BookingConfirmedV1>
{
    public Task Consume(ConsumeContext<BookingConfirmedV1> context) => store.RecordAsync(
        context.Message.EventId, context.Message.BookingId, context.Message.CorrelationId, context.Message, context.CancellationToken);
}

public sealed class BookingCancelledConsumer(NotificationStore store) : IConsumer<BookingCancelledV1>
{
    public Task Consume(ConsumeContext<BookingCancelledV1> context) => store.RecordAsync(
        context.Message.EventId, context.Message.BookingId, context.Message.CorrelationId, context.Message, context.CancellationToken);
}
