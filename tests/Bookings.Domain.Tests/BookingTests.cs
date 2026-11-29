using Bookings.Domain;
using Bookings.Domain.Common;
using Microsoft.Extensions.Time.Testing;

namespace Bookings.Domain.Tests;

public class BookingTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _clock = new(Now);

    private static Customer NewCustomer() => new("Ana", new Email("ana@example.com"));

    private static DateRange Period(DateTimeOffset start) => new(start, start.AddHours(1));

    [Fact]
    public void Create_ConDatosValidos_QuedaPendienteYRegistraEvento()
    {
        var booking = Booking.Create(new ResourceId("Room-A"), NewCustomer(), Period(Now.AddHours(2)), _clock);

        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(Now, booking.CreatedAt);
        var created = Assert.IsType<BookingCreated>(Assert.Single(booking.DomainEvents));
        Assert.Equal(booking.Id, created.BookingId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Create_ConInicioNoPosteriorAlReloj_LanzaStartInPast(int offsetMinutes)
    {
        var ex = Assert.Throws<DomainException>(() =>
            Booking.Create(new ResourceId("Room-A"), NewCustomer(), Period(Now.AddMinutes(offsetMinutes)), _clock));

        Assert.Equal("booking.start_in_past", ex.Code);
        Assert.Equal(DomainErrorKind.Validation, ex.Kind);
    }

    [Fact]
    public void Create_UsaElRelojInyectado()
    {
        var start = Now.AddMinutes(30);
        _clock.SetUtcNow(Now.AddHours(1));

        Assert.Throws<DomainException>(() => Booking.Create(new ResourceId("Room-A"), NewCustomer(), Period(start), _clock));
    }
}
