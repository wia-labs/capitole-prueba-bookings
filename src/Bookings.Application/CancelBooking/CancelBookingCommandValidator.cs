using Bookings.Domain;
using FluentValidation;

namespace Bookings.Application.CancelBooking;

public sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Must(value => value is null || value.Trim().Length <= Booking.ReasonMaxLength)
            .WithMessage($"El motivo no puede superar {Booking.ReasonMaxLength} caracteres.")
            .OverridePropertyName("reason");
    }
}
