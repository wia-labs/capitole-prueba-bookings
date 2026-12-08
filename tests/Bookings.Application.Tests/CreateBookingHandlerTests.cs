using Bookings.Application.Abstractions;
using Bookings.Application.CreateBooking;
using Bookings.Domain;
using Bookings.Domain.Common;

namespace Bookings.Application.Tests;

public class CreateBookingHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeClock _clock = new(Now);
    private readonly FakeBookingRepository _repository = new();

    private CreateBookingHandler Handler() => new(_repository, _clock);

    [Fact]
    public async Task Handle_ConDatosValidos_GuardaReservaPendiente()
    {
        var command = new CreateBookingCommand("Room-A", "Ana", "ana@example.com", Now.AddHours(2), Now.AddHours(3));

        var result = await Handler().Handle(command, CancellationToken.None);

        var saved = Assert.Single(_repository.Added);
        Assert.True(result.IsSuccess);
        Assert.Equal(saved.Id.Value, result.Value);
        Assert.Equal(BookingStatus.Pending, saved.Status);
        Assert.Equal(new ResourceId("Room-A"), saved.ResourceId);
        Assert.Equal(new Customer("Ana", new Email("ana@example.com")), saved.Customer);
    }

    [Fact]
    public async Task Handle_ConInicioEnElPasado_LanzaErrorDeDominioYNoGuarda()
    {
        var command = new CreateBookingCommand("Room-A", "Ana", "ana@example.com", Now.AddHours(-1), Now.AddHours(1));

        var ex = await Assert.ThrowsAsync<DomainException>(() => Handler().Handle(command, CancellationToken.None));

        Assert.Equal("booking.start_in_past", ex.Code);
        Assert.Empty(_repository.Added);
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public List<Booking> Added { get; } = [];

        public Task AddAsync(Booking booking, CancellationToken cancellationToken)
        {
            Added.Add(booking);
            return Task.CompletedTask;
        }
    }
}
