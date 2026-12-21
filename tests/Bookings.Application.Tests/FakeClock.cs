using Bookings.Application.Abstractions.Clock;

namespace Bookings.Application.Tests;

internal sealed class FakeClock(DateTimeOffset now) : IDateTimeOffsetProvider
{
    public DateTimeOffset currentTime { get; set; } = now;
}
