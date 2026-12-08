using Bookings.Application.Abstractions.Clock;
using Bookings.Domain;
using FluentValidation;

namespace Bookings.Application.CreateBooking;

// Las claves de error coinciden con los campos del cuerpo de la petición.
public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator(IDateTimeOffsetProvider clock)
    {
        RuleFor(x => x.ResourceId)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("El recurso es obligatorio.")
            .Must(value => value is null || value.Trim().Length <= ResourceId.MaxLength)
            .WithMessage($"El recurso no puede superar {ResourceId.MaxLength} caracteres.")
            .OverridePropertyName("resourceId");

        RuleFor(x => x.CustomerName)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("El nombre del cliente es obligatorio.")
            .Must(value => value is null || value.Trim().Length <= Customer.NameMaxLength)
            .WithMessage($"El nombre del cliente no puede superar {Customer.NameMaxLength} caracteres.")
            .OverridePropertyName("customer.name");

        RuleFor(x => x.CustomerEmail)
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("El email es obligatorio.")
            .Must(value => string.IsNullOrWhiteSpace(value) || Email.IsValid(value))
            .WithMessage("El email no tiene un formato válido.")
            .OverridePropertyName("customer.email");

        RuleFor(x => x.Start)
            .Must(start => start > clock.currentTime).WithMessage("El inicio de la reserva debe estar en el futuro.")
            .OverridePropertyName("start");

        RuleFor(x => x.End)
            .Must((command, end) => command.Start < end).WithMessage("El fin debe ser posterior al inicio.")
            .OverridePropertyName("end");
    }
}
