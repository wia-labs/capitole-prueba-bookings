using Bookings.Domain;
using Bookings.Domain.Common;

namespace Bookings.Domain.Tests;

public class DateRangeTests
{
    private static readonly DateTimeOffset Nine = new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static DateRange Range(int fromHour, int toHour) =>
        new(Nine.AddHours(fromHour - 9), Nine.AddHours(toHour - 9));

    [Theory]
    [InlineData(10, 10)]
    [InlineData(11, 10)]
    public void Constructor_InicioNoAnteriorAlFin_LanzaDomainException(int from, int to)
    {
        var ex = Assert.Throws<DomainException>(() => Range(from, to));

        Assert.Equal("booking.invalid_range", ex.Code);
        Assert.Equal("end", ex.Field);
    }

    [Fact]
    public void Constructor_NormalizaAUtc()
    {
        var range = new DateRange(
            new DateTimeOffset(2030, 1, 1, 10, 0, 0, TimeSpan.FromHours(2)),
            new DateTimeOffset(2030, 1, 1, 11, 0, 0, TimeSpan.FromHours(2)));

        Assert.Equal(TimeSpan.Zero, range.Start.Offset);
        Assert.Equal(new DateTimeOffset(2030, 1, 1, 8, 0, 0, TimeSpan.Zero), range.Start);
    }

    [Theory]
    [InlineData(10, 11, 10, 11, true)]
    [InlineData(10, 12, 11, 13, true)]
    [InlineData(10, 14, 11, 12, true)]
    [InlineData(10, 11, 11, 12, false)]
    [InlineData(11, 12, 10, 11, false)]
    [InlineData(10, 11, 12, 13, false)]
    public void Overlaps_UsaIntervalosSemiabiertos(int aFrom, int aTo, int bFrom, int bTo, bool expected)
    {
        Assert.Equal(expected, Range(aFrom, aTo).Overlaps(Range(bFrom, bTo)));
        Assert.Equal(expected, Range(bFrom, bTo).Overlaps(Range(aFrom, aTo)));
    }

    [Fact]
    public void Igualdad_PorValor()
    {
        Assert.Equal(Range(10, 11), Range(10, 11));
    }
}
