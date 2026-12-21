using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.GetBookings;

internal sealed class GetBookingsHandler(IBookingReadStore readStore)
    : IQueryHandler<GetBookingsQuery, PagedResult<BookingDto>>
{
    public async Task<Result<PagedResult<BookingDto>>> Handle(GetBookingsQuery query, CancellationToken cancellationToken)
    {
        ResourceId? resourceId = string.IsNullOrWhiteSpace(query.ResourceId) ? null : new ResourceId(query.ResourceId);
        var filter = new BookingsFilterSpec(resourceId, query.From, query.To);

        BookingSort.TryParse(query.Sort, out var sort);

        return await readStore.SearchAsync(filter, sort, query.Page, query.PageSize, cancellationToken);
    }
}
