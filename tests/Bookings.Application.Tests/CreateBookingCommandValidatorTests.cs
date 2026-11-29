using Bookings.Application.CreateBooking;
using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;

namespace Bookings.Application.Tests;

public class CreateBookingCommandValidatorTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private readonly CreateBookingCommandValidator _validator = new(new FakeTimeProvider(Now));

    private static CreateBookingCommand Valid() =>
        new("Room-A", "Ana", "ana@example.com", Now.AddHours(2), Now.AddHours(3));

    [Fact]
    public void ComandoValido_NoTieneErrores()
    {
        Assert.True(_validator.TestValidate(Valid()).IsValid);
    }

    [Fact]
    public void InicioEnElPasado_ErrorEnStart()
    {
        var result = _validator.TestValidate(Valid() with { Start = Now.AddMinutes(-1), End = Now.AddHours(1) });

        result.ShouldHaveValidationErrorFor("start");
        result.ShouldNotHaveValidationErrorFor("end");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    public void InicioNoAnteriorAlFin_ErrorEnEnd(int endHour)
    {
        var result = _validator.TestValidate(Valid() with { End = Now.AddHours(endHour) });

        result.ShouldHaveValidationErrorFor("end");
    }

    [Fact]
    public void ClienteInvalido_ErroresPorCampo()
    {
        var result = _validator.TestValidate(Valid() with { ResourceId = " ", CustomerName = new string('a', 101), CustomerEmail = "nope" });

        result.ShouldHaveValidationErrorFor("resourceId");
        result.ShouldHaveValidationErrorFor("customer.name");
        result.ShouldHaveValidationErrorFor("customer.email");
    }
}
