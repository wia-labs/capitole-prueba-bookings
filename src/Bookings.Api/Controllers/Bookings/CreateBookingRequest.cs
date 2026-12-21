namespace Bookings.Api.Controllers.Bookings
{
    public sealed record CreateBookingRequest(
        string? ResourceId,
        CustomerRequest? Customer,
        DateTimeOffset Start,
        DateTimeOffset End);

    public sealed record CustomerRequest(string? Name, string? Email);
}
