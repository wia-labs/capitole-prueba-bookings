using Bookings.Application;
using Bookings.Application.Abstractions;
using Bookings.Application.GetBookings;
using Bookings.Domain;
using Bookings.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence;

internal sealed class BookingReadStore(BookingsDbContext context) : IBookingReadStore
{
    public async Task<BookingDto?> GetByIdAsync(
        Specification<Booking> specification,
        CancellationToken cancellationToken)
    {
        return await context.Bookings
            .AsNoTracking()
            .Where(specification.ToExpression())
            .Select(b => new BookingDto(
                b.Id.Value,
                b.ResourceId.Value,
                new CustomerDto(b.Customer.Name, b.Customer.Email.Value),
                b.Period.Start,
                b.Period.End,
                b.Status.ToString(),
                b.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<BookingDto>> SearchAsync(
        Specification<Booking> filter,
        BookingSort sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.Bookings.AsNoTracking().Where(filter.ToExpression());

        var totalCount = await query.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return new PagedResult<BookingDto>([], page, pageSize, 0);
        }

        var items = await ApplySort(query, sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BookingDto(
                b.Id.Value,
                b.ResourceId.Value,
                new CustomerDto(b.Customer.Name, b.Customer.Email.Value),
                b.Period.Start,
                b.Period.End,
                b.Status.ToString(),
                b.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<BookingDto>(items, page, pageSize, totalCount);
    }

    // El desempate por Id mantiene estable la paginación cuando el campo de orden se repite.
    private static IQueryable<Booking> ApplySort(IQueryable<Booking> query, BookingSort sort)
    {
        var ordered = sort.Field switch
        {
            BookingSortField.End => Order(query, b => b.Period.End, sort.Descending),
            BookingSortField.CreatedAt => Order(query, b => b.CreatedAt, sort.Descending),
            BookingSortField.ResourceId => Order(query, b => b.ResourceId, sort.Descending),
            BookingSortField.Status => Order(query, b => b.Status, sort.Descending),
            _ => Order(query, b => b.Period.Start, sort.Descending),
        };

        return ordered.ThenBy(b => b.Id);
    }

    private static IOrderedQueryable<Booking> Order<TKey>(
        IQueryable<Booking> query,
        System.Linq.Expressions.Expression<Func<Booking, TKey>> key,
        bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);
}
