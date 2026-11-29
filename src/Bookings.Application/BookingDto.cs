using Bookings.Domain;

namespace Bookings.Application;

public sealed record CustomerDto(string Name, string Email);

public sealed record BookingDto(
    Guid Id,
    string ResourceId,
    CustomerDto Customer,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Status,
    DateTimeOffset CreatedAt)
{
    public static BookingDto From(Booking booking) => new(
        booking.Id.Value,
        booking.ResourceId.Value,
        new CustomerDto(booking.Customer.Name, booking.Customer.Email.Value),
        booking.Period.Start,
        booking.Period.End,
        booking.Status.ToString(),
        booking.CreatedAt);
}
