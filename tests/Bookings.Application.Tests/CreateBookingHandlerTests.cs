using Bookings.Application.Abstractions;
using Bookings.Application.CreateBooking;
using Bookings.Domain;
using Bookings.Domain.Common;
using Microsoft.Extensions.Time.Testing;

namespace Bookings.Application.Tests;

public class CreateBookingHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly FakeBookingRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CreateBookingHandler Handler() => new(_repository, _unitOfWork, _clock);

    [Fact]
    public async Task Handle_ConDatosValidos_GuardaReservaPendienteConUnSoloCommit()
    {
        var command = new CreateBookingCommand("Room-A", "Ana", "ana@example.com", Now.AddHours(2), Now.AddHours(3));

        var dto = await Handler().Handle(command, CancellationToken.None);

        var saved = Assert.Single(_repository.Added);
        Assert.Equal(1, _unitOfWork.Commits);
        Assert.Equal(saved.Id.Value, dto.Id);
        Assert.Equal("Pending", dto.Status);
        Assert.Equal("Room-A", dto.ResourceId);
        Assert.Equal(new CustomerDto("Ana", "ana@example.com"), dto.Customer);
    }

    [Fact]
    public async Task Handle_ConInicioEnElPasado_LanzaErrorDeDominioYNoGuarda()
    {
        var command = new CreateBookingCommand("Room-A", "Ana", "ana@example.com", Now.AddHours(-1), Now.AddHours(1));

        var ex = await Assert.ThrowsAsync<DomainException>(() => Handler().Handle(command, CancellationToken.None));

        Assert.Equal("booking.start_in_past", ex.Code);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _unitOfWork.Commits);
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

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            Commits++;
            return Task.FromResult(1);
        }
    }
}
