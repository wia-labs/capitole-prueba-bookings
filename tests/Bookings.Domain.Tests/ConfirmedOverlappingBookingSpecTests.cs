using Bookings.Domain.Specifications;

namespace Bookings.Domain.Tests;

public class ConfirmedOverlappingBookingSpecTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly ResourceId RoomA = new("Room-A");

    private static DateRange Range(double startHour, double endHour) => new(Now.AddHours(startHour), Now.AddHours(endHour));

    private static Booking BookingOn(string resource, DateRange period, bool confirmed)
    {
        var booking = Booking.Create(new ResourceId(resource), new Customer("Ana", new Email("ana@example.com")), period, Now);
        if (confirmed)
        {
            booking.Confirm(false, Now);
        }

        return booking;
    }

    private static ConfirmedOverlappingBookingSpec SpecFor(DateRange range, BookingId? exclude = null) =>
        new(RoomA, range, exclude ?? BookingId.New());

    [Theory]
    [InlineData(2.5, 3.5, true)]  // solape parcial por el final
    [InlineData(1.5, 2.5, true)]  // solape parcial por el inicio
    [InlineData(2, 3, true)]      // mismo intervalo
    [InlineData(1, 5, true)]      // contiene al existente
    [InlineData(2.25, 2.75, true)] // contenido en el existente
    [InlineData(3, 4, false)]     // adyacente por el final
    [InlineData(1, 2, false)]     // adyacente por el inicio
    [InlineData(4, 5, false)]     // posterior
    public void Evalua_SolapeSemiabiertoContraUnaConfirmada(double startHour, double endHour, bool expected)
    {
        var confirmed = BookingOn("Room-A", Range(2, 3), confirmed: true);

        Assert.Equal(expected, SpecFor(Range(startHour, endHour)).IsSatisfiedBy(confirmed));
    }

    [Fact]
    public void IgnoraLasReservasPendientes()
    {
        var pending = BookingOn("Room-A", Range(2, 3), confirmed: false);

        Assert.False(SpecFor(Range(2, 3)).IsSatisfiedBy(pending));
    }

    [Fact]
    public void IgnoraLasReservasDeOtroRecurso()
    {
        var other = BookingOn("Room-B", Range(2, 3), confirmed: true);

        Assert.False(SpecFor(Range(2, 3)).IsSatisfiedBy(other));
    }

    [Fact]
    public void ExcluyeLaReservaIndicada()
    {
        var confirmed = BookingOn("Room-A", Range(2, 3), confirmed: true);

        Assert.False(SpecFor(Range(2, 3), confirmed.Id).IsSatisfiedBy(confirmed));
    }

    [Fact]
    public void ComparaEnUtcAunqueElRangoLlegueConOffset()
    {
        var confirmed = BookingOn("Room-A", Range(2, 3), confirmed: true);
        var withOffset = new DateRange(Now.AddHours(2.5).ToOffset(TimeSpan.FromHours(-3)), Now.AddHours(4).ToOffset(TimeSpan.FromHours(-3)));

        Assert.True(SpecFor(withOffset).IsSatisfiedBy(confirmed));
    }
}
