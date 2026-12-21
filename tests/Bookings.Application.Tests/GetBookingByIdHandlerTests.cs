using Bookings.Application.Abstractions;
using Bookings.Application.GetBookingById;
using Bookings.Application.GetBookings;
using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.Tests;

public class GetBookingByIdHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeReadStore _store = new();

    private GetBookingByIdHandler Handler() => new(_store);

    private static BookingDto Dto(Guid id) =>
        new(id, "Room-A", new CustomerDto("Ana", "ana@example.com"), Now.AddHours(2), Now.AddHours(3), "Pending", Now);

    [Fact]
    public async Task Handle_ConReservaExistente_DevuelveElDto()
    {
        var id = Guid.NewGuid();
        _store.Bookings[id] = Dto(id);

        var result = await Handler().Handle(new GetBookingByIdQuery(id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Dto(id), result.Value);
        Assert.IsType<BookingByIdSpec>(_store.Specification);
        Assert.Equal(id, Assert.IsType<BookingByIdSpec>(_store.Specification).BookingId.Value);
    }

    [Fact]
    public async Task Handle_ConReservaInexistente_DevuelveErrorNotFound()
    {
        var id = Guid.NewGuid();

        var result = await Handler().Handle(new GetBookingByIdQuery(id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.NotFoundCode, result.Error.Code);
    }

    [Fact]
    public async Task Handle_ConIdVacio_DevuelveNotFoundSinConsultarElAlmacen()
    {
        var result = await Handler().Handle(new GetBookingByIdQuery(Guid.Empty), CancellationToken.None);

        Assert.Equal(BookingErrors.NotFoundCode, result.Error.Code);
        Assert.Equal(0, _store.GetByIdCalls);
    }

    private sealed class FakeReadStore : IBookingReadStore
    {
        public Dictionary<Guid, BookingDto> Bookings { get; } = [];

        public int GetByIdCalls { get; private set; }

        public Specification<Booking>? Specification { get; private set; }

        public Task<BookingDto?> GetByIdAsync(
            Specification<Booking> specification,
            CancellationToken cancellationToken)
        {
            GetByIdCalls++;
            Specification = specification;

            var id = specification is BookingByIdSpec byId
                ? byId.BookingId.Value
                : Guid.Empty;

            return Task.FromResult(Bookings.GetValueOrDefault(id));
        }

        public Task<PagedResult<BookingDto>> SearchAsync(
            Specification<Booking> filter,
            BookingSort sort,
            int page,
            int pageSize,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
