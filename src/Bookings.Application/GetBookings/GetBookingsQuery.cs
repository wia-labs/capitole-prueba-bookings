using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.GetBookings;

public sealed record GetBookingsQuery(
    string? ResourceId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page = GetBookingsQuery.DefaultPage,
    int PageSize = GetBookingsQuery.DefaultPageSize,
    string? Sort = null) : IQuery<PagedResult<BookingDto>>
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
