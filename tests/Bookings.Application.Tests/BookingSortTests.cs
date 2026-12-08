using Bookings.Application.GetBookings;

namespace Bookings.Application.Tests;

public class BookingSortTests
{
    [Theory]
    [InlineData(null, BookingSortField.Start, false)]
    [InlineData("", BookingSortField.Start, false)]
    [InlineData("start", BookingSortField.Start, false)]
    [InlineData("-start", BookingSortField.Start, true)]
    [InlineData("END", BookingSortField.End, false)]
    [InlineData("-createdAt", BookingSortField.CreatedAt, true)]
    [InlineData(" resourceId ", BookingSortField.ResourceId, false)]
    [InlineData("-status", BookingSortField.Status, true)]
    public void TryParse_ConValorValido_DevuelveCampoYDireccion(string? value, BookingSortField field, bool descending)
    {
        Assert.True(BookingSort.TryParse(value, out var sort));
        Assert.Equal(new BookingSort(field, descending), sort);
    }

    [Theory]
    [InlineData("nombre")]
    [InlineData("-")]
    [InlineData("--start")]
    [InlineData("0")]
    [InlineData("start,end")]
    public void TryParse_ConValorInvalido_DevuelveFalse(string value)
    {
        Assert.False(BookingSort.TryParse(value, out _));
    }
}
