using Bookings.Application.CancelBooking;
using FluentValidation.TestHelper;

namespace Bookings.Application.Tests;

public class CancelBookingCommandValidatorTests
{
    private readonly CancelBookingCommandValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Cambio de planes")]
    public void MotivoOpcionalYCorto_EsValido(string? reason)
    {
        Assert.True(_validator.TestValidate(new CancelBookingCommand(Guid.NewGuid(), reason)).IsValid);
    }

    [Fact]
    public void MotivoDemasiadoLargo_ErrorEnReason()
    {
        var command = new CancelBookingCommand(Guid.NewGuid(), new string('x', 501));

        _validator.TestValidate(command).ShouldHaveValidationErrorFor("reason");
    }
}
