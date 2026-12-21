using Bookings.Application.Abstractions;
using Bookings.Application.GetBookings;
using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.Tests;

public class GetBookingsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeReadStore _store = new();

    private GetBookingsHandler Handler() => new(_store);

    private static Booking BookingAt(string resource, int startHour, int endHour) =>
        Booking.Create(
            new ResourceId(resource),
            new Customer("Ana", new Email("ana@example.com")),
            new DateRange(Now.AddHours(startHour), Now.AddHours(endHour)),
            Now);

    [Fact]
    public async Task Handle_TraduceLaQueryAUnaSpecYLaPasaAlPuerto()
    {
        var query = new GetBookingsQuery("Room-A", Now.AddHours(2), Now.AddHours(4), 3, 10, "-end");

        var result = await Handler().Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new BookingSort(BookingSortField.End, true), _store.Sort);
        Assert.Equal(3, _store.Page);
        Assert.Equal(10, _store.PageSize);
        Assert.True(_store.Filter!.IsSatisfiedBy(BookingAt("Room-A", 3, 5)));
        Assert.False(_store.Filter.IsSatisfiedBy(BookingAt("Room-B", 3, 5)));
        Assert.False(_store.Filter.IsSatisfiedBy(BookingAt("Room-A", 4, 5)));
    }

    [Fact]
    public async Task Handle_SinOrdenNiRecurso_UsaOrdenPorDefectoYNoFiltraPorRecurso()
    {
        await Handler().Handle(new GetBookingsQuery(" ", null, null), CancellationToken.None);

        Assert.Equal(BookingSort.Default, _store.Sort);
        Assert.True(_store.Filter!.IsSatisfiedBy(BookingAt("Room-B", 1, 2)));
    }

    [Fact]
    public async Task Handle_DevuelveLaPaginaDelPuerto()
    {
        var result = await Handler().Handle(new GetBookingsQuery(null, null, null, 2, 5), CancellationToken.None);

        Assert.Equal(2, result.Value.Page);
        Assert.Equal(5, result.Value.PageSize);
        Assert.Equal(42, result.Value.TotalCount);
    }

    private sealed class FakeReadStore : IBookingReadStore
    {
        public Specification<Booking>? Filter { get; private set; }

        public BookingSort Sort { get; private set; }

        public int Page { get; private set; }

        public int PageSize { get; private set; }

        public Task<BookingDto?> GetByIdAsync(
            Specification<Booking> specification,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PagedResult<BookingDto>> SearchAsync(
            Specification<Booking> filter,
            BookingSort sort,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
        {
            Filter = filter;
            Sort = sort;
            Page = page;
            PageSize = pageSize;
            return Task.FromResult(new PagedResult<BookingDto>([], page, pageSize, 42));
        }
    }
}
