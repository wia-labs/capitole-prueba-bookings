using Bookings.Domain.Common;

namespace Bookings.Domain.Tests;

public class BookingTransitionsTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private static Booking NewBooking() =>
        Booking.Create(
            new ResourceId("Room-A"),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(2), Now.AddHours(3)),
            Now);

    private static Booking ConfirmedBooking()
    {
        var booking = NewBooking();
        booking.Confirm(false, Now);
        return booking;
    }

    private static Booking CancelledBooking()
    {
        var booking = NewBooking();
        booking.Cancel(null, Now);
        return booking;
    }

    [Fact]
    public void Confirm_ConReservaPendienteSinSolape_PasaAConfirmedYRegistraElEvento()
    {
        var booking = NewBooking();

        booking.Confirm(false, Now.AddMinutes(1));

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        var confirmed = Assert.IsType<BookingConfirmed>(booking.GetDomainEvents().Last());
        Assert.Equal(booking.Id, confirmed.BookingId);
        Assert.Equal(booking.Period, confirmed.Period);
        Assert.Equal(booking.Customer.Email, confirmed.CustomerEmail);
        Assert.Equal(Now.AddMinutes(1), confirmed.OccurredAt);
    }

    [Fact]
    public void Confirm_ConSolape_LanzaConflictoYNoCambiaElEstado()
    {
        var booking = NewBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Confirm(true, Now));

        Assert.Equal("booking.overlap", ex.Code);
        Assert.Equal(DomainErrorKind.Conflict, ex.Kind);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.DoesNotContain(booking.GetDomainEvents(), e => e is BookingConfirmed);
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Cancelled)]
    public void Confirm_ConReservaQueNoEstaPendiente_LanzaTransicionInvalida(BookingStatus status)
    {
        var booking = status == BookingStatus.Confirmed ? ConfirmedBooking() : CancelledBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Confirm(false, Now));

        Assert.Equal("booking.invalid_transition", ex.Code);
        Assert.Equal(DomainErrorKind.InvalidState, ex.Kind);
        Assert.Equal(status, booking.Status);
    }

    [Fact]
    public void Confirm_ConReservaCanceladaYSolape_PrevaleceLaTransicionInvalida()
    {
        var ex = Assert.Throws<DomainException>(() => CancelledBooking().Confirm(true, Now));

        Assert.Equal("booking.invalid_transition", ex.Code);
    }

    [Fact]
    public void Cancel_ConReservaPendiente_PasaACancelledConMotivo()
    {
        var booking = NewBooking();

        booking.Cancel("  Cambio de planes  ", Now.AddMinutes(5));

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        var cancelled = Assert.IsType<BookingCancelled>(booking.GetDomainEvents().Last());
        Assert.Equal("Cambio de planes", cancelled.Reason);
        Assert.Equal(Now.AddMinutes(5), cancelled.OccurredAt);
        Assert.Equal(booking.Customer.Email, cancelled.CustomerEmail);
    }

    [Fact]
    public void Cancel_ConReservaConfirmada_PasaACancelled()
    {
        var booking = ConfirmedBooking();

        booking.Cancel(null, Now);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_SinMotivo_RegistraMotivoNulo(string? reason)
    {
        var booking = NewBooking();

        booking.Cancel(reason, Now);

        Assert.Null(Assert.IsType<BookingCancelled>(booking.GetDomainEvents().Last()).Reason);
    }

    [Fact]
    public void Cancel_ConReservaYaCancelada_LanzaTransicionInvalida()
    {
        var booking = CancelledBooking();
        var eventsBefore = booking.GetDomainEvents().Count;

        var ex = Assert.Throws<DomainException>(() => booking.Cancel("otra vez", Now));

        Assert.Equal("booking.invalid_transition", ex.Code);
        Assert.Equal(DomainErrorKind.InvalidState, ex.Kind);
        Assert.Equal(eventsBefore, booking.GetDomainEvents().Count);
    }

    [Fact]
    public void Cancel_ConMotivoDemasiadoLargo_LanzaErrorDeValidacionYNoCambiaElEstado()
    {
        var booking = NewBooking();

        var ex = Assert.Throws<DomainException>(() => booking.Cancel(new string('x', Booking.ReasonMaxLength + 1), Now));

        Assert.Equal("booking.reason_too_long", ex.Code);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }
}
