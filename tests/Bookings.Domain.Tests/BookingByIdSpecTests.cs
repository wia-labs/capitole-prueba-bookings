using Bookings.Domain.Specifications;

namespace Bookings.Domain.Tests;

public class BookingByIdSpecTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ConIdCoincidente_AceptaLaReserva()
    {
        var booking = Booking.Create(
            new ResourceId("Room-A"),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(2), Now.AddHours(3)),
            Now);

        Assert.True(new BookingByIdSpec(booking.Id).IsSatisfiedBy(booking));
    }

    [Fact]
    public void ConIdDistinto_RechazaLaReserva()
    {
        var booking = Booking.Create(
            new ResourceId("Room-A"),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(2), Now.AddHours(3)),
            Now);

        Assert.False(new BookingByIdSpec(BookingId.New()).IsSatisfiedBy(booking));
    }
}
