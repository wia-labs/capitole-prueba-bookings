using Bookings.Application.GetBookings;
using FluentValidation.TestHelper;

namespace Bookings.Application.Tests;

public class GetBookingsQueryValidatorTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly GetBookingsQueryValidator _validator = new();

    private static GetBookingsQuery Valid() => new(null, null, null);

    [Fact]
    public void ValoresPorDefecto_SonValidos()
    {
        Assert.True(_validator.TestValidate(Valid()).IsValid);
    }

    [Fact]
    public void FiltrosYOrdenValidos_NoTienenErrores()
    {
        var query = new GetBookingsQuery("Room-A", Now, Now.AddHours(1), 2, 100, "-createdAt");

        Assert.True(_validator.TestValidate(query).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PaginaMenorQueUno_ErrorEnPage(int page)
    {
        _validator.TestValidate(Valid() with { Page = page }).ShouldHaveValidationErrorFor("page");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void TamanoDePaginaFueraDeRango_ErrorEnPageSize(int pageSize)
    {
        _validator.TestValidate(Valid() with { PageSize = pageSize }).ShouldHaveValidationErrorFor("pageSize");
    }

    [Theory]
    [InlineData("nombre")]
    [InlineData("-")]
    [InlineData("1")]
    public void OrdenDesconocido_ErrorEnSort(string sort)
    {
        _validator.TestValidate(Valid() with { Sort = sort }).ShouldHaveValidationErrorFor("sort");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToNoPosteriorAFrom_ErrorEnTo(int hours)
    {
        var result = _validator.TestValidate(Valid() with { From = Now, To = Now.AddHours(hours) });

        result.ShouldHaveValidationErrorFor("to");
    }

    [Fact]
    public void RecursoDemasiadoLargo_ErrorEnResourceId()
    {
        _validator.TestValidate(Valid() with { ResourceId = new string('a', 101) }).ShouldHaveValidationErrorFor("resourceId");
    }
}
