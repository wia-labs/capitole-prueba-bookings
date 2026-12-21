using Bookings.Domain.Specifications;

namespace Bookings.Domain.Tests;

public class BookingsFilterSpecTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private static Booking BookingAt(string resource, int startHour, int endHour) =>
        Booking.Create(
            new ResourceId(resource),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(startHour), Now.AddHours(endHour)),
            Now.AddHours(-1));

    [Fact]
    public void SinCriterios_AceptaCualquierReserva()
    {
        Assert.True(new BookingsFilterSpec(null, null, null).IsSatisfiedBy(BookingAt("Room-A", 2, 3)));
    }

    [Fact]
    public void ConRecurso_SoloAceptaEseRecurso()
    {
        var spec = new BookingsFilterSpec(new ResourceId("Room-A"), null, null);

        Assert.True(spec.IsSatisfiedBy(BookingAt("Room-A", 2, 3)));
        Assert.False(spec.IsSatisfiedBy(BookingAt("Room-B", 2, 3)));
    }

    [Theory]
    [InlineData(2, 4, true)]   // solapa por dentro
    [InlineData(1, 3, true)]   // solapa el inicio
    [InlineData(3, 5, true)]   // solapa el final
    [InlineData(0, 6, true)]   // contiene el rango
    [InlineData(1, 2, false)]  // termina justo en from: adyacente
    [InlineData(4, 5, false)]  // empieza justo en to: adyacente
    [InlineData(5, 6, false)]  // posterior
    public void ConRango_AceptaSoloLasReservasQueIntersectan(int startHour, int endHour, bool expected)
    {
        var spec = new BookingsFilterSpec(null, Now.AddHours(2), Now.AddHours(4));

        Assert.Equal(expected, spec.IsSatisfiedBy(BookingAt("Room-A", startHour, endHour)));
    }

    [Fact]
    public void SoloFrom_ExcluyeLasReservasTerminadasAntes()
    {
        var spec = new BookingsFilterSpec(null, Now.AddHours(3), null);

        Assert.False(spec.IsSatisfiedBy(BookingAt("Room-A", 1, 3)));
        Assert.True(spec.IsSatisfiedBy(BookingAt("Room-A", 2, 4)));
    }

    [Fact]
    public void SoloTo_ExcluyeLasReservasQueEmpiezanDespues()
    {
        var spec = new BookingsFilterSpec(null, null, Now.AddHours(3));

        Assert.False(spec.IsSatisfiedBy(BookingAt("Room-A", 3, 4)));
        Assert.True(spec.IsSatisfiedBy(BookingAt("Room-A", 2, 4)));
    }

    [Fact]
    public void ConFechasConOffset_ComparaEnUtc()
    {
        var spec = new BookingsFilterSpec(null, Now.AddHours(2).ToOffset(TimeSpan.FromHours(-3)), null);

        Assert.True(spec.IsSatisfiedBy(BookingAt("Room-A", 1, 3)));
        Assert.False(spec.IsSatisfiedBy(BookingAt("Room-A", 1, 2)));
    }
}
