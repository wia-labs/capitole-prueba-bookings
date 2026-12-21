using Bookings.Application.CancelBooking;
using Bookings.Application.ConfirmBooking;
using Bookings.Domain;
using Bookings.Domain.Common;

namespace Bookings.Application.Tests;

public class ConfirmBookingHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeClock _clock = new(Now);
    private readonly FakeBookingRepository _repository = new();

    private ConfirmBookingHandler Handler() => new(_repository, _clock);

    private Booking Seed(string resource, int startHour, int endHour, bool confirmed = false)
    {
        var booking = Booking.Create(
            new ResourceId(resource),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(startHour), Now.AddHours(endHour)),
            Now);
        if (confirmed)
        {
            booking.Confirm(false, Now);
        }

        _repository.Seed(booking);
        return booking;
    }

    [Fact]
    public async Task Handle_SinSolape_ConfirmaYBloqueaElRecurso()
    {
        var booking = Seed("Room-A", 2, 3);

        var result = await Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Confirmed", result.Value.Status);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal([booking.ResourceId], _repository.Locked);
    }

    [Fact]
    public async Task Handle_ConSolapeConOtraConfirmada_LanzaConflictoYNoCambiaElEstado()
    {
        Seed("Room-A", 2, 3, confirmed: true);
        var booking = Seed("Room-A", 2, 4);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None));

        Assert.Equal("booking.overlap", ex.Code);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public async Task Handle_ConReservaAdyacenteConfirmada_Confirma()
    {
        Seed("Room-A", 2, 3, confirmed: true);
        var booking = Seed("Room-A", 3, 4);

        var result = await Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
    }

    [Fact]
    public async Task Handle_ConConfirmadaSolapadaEnOtroRecurso_Confirma()
    {
        Seed("Room-B", 2, 3, confirmed: true);
        var booking = Seed("Room-A", 2, 3);

        var result = await Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ConPendienteSolapadaConOtraPendiente_Confirma()
    {
        Seed("Room-A", 2, 3);
        var booking = Seed("Room-A", 2, 3);

        var result = await Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_ConReservaYaConfirmada_LanzaTransicionInvalida()
    {
        var booking = Seed("Room-A", 2, 3, confirmed: true);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(new ConfirmBookingCommand(booking.Id.Value), CancellationToken.None));

        Assert.Equal("booking.invalid_transition", ex.Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_ConReservaInexistente_DevuelveNotFound(bool emptyId)
    {
        var id = emptyId ? Guid.Empty : Guid.NewGuid();

        var result = await Handler().Handle(new ConfirmBookingCommand(id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.NotFoundCode, result.Error.Code);
        Assert.Empty(_repository.Locked);
    }
}

public class CancelBookingHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeClock _clock = new(Now);
    private readonly FakeBookingRepository _repository = new();

    private CancelBookingHandler Handler() => new(_repository, _clock);

    private Booking Seed()
    {
        var booking = Booking.Create(
            new ResourceId("Room-A"),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(2), Now.AddHours(3)),
            Now);
        _repository.Seed(booking);
        return booking;
    }

    [Fact]
    public async Task Handle_ConReservaPendiente_CancelaConMotivo()
    {
        var booking = Seed();

        var result = await Handler().Handle(new CancelBookingCommand(booking.Id.Value, "Sin presupuesto"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Cancelled", result.Value.Status);
        var cancelled = Assert.IsType<BookingCancelled>(booking.GetDomainEvents().Last());
        Assert.Equal("Sin presupuesto", cancelled.Reason);
    }

    [Fact]
    public async Task Handle_ConReservaYaCancelada_LanzaTransicionInvalida()
    {
        var booking = Seed();
        booking.Cancel(null, Now);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Handler().Handle(new CancelBookingCommand(booking.Id.Value, null), CancellationToken.None));

        Assert.Equal("booking.invalid_transition", ex.Code);
    }

    [Fact]
    public async Task Handle_ConReservaInexistente_DevuelveNotFound()
    {
        var result = await Handler().Handle(new CancelBookingCommand(Guid.NewGuid(), null), CancellationToken.None);

        Assert.Equal(BookingErrors.NotFoundCode, result.Error.Code);
    }
}
