using Bookings.Domain;
using FluentValidation;

namespace Bookings.Application.GetBookings;

// Las claves de error coinciden con los parámetros de la query string.
public sealed class GetBookingsQueryValidator : AbstractValidator<GetBookingsQuery>
{
    public GetBookingsQueryValidator()
    {
        RuleFor(x => x.ResourceId)
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length <= ResourceId.MaxLength)
            .WithMessage($"El recurso no puede superar {ResourceId.MaxLength} caracteres.")
            .OverridePropertyName("resourceId");

        RuleFor(x => x.To)
            .Must((query, to) => query.From is null || to is null || query.From < to)
            .WithMessage("'to' debe ser posterior a 'from'.")
            .OverridePropertyName("to");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual que 1.")
            .OverridePropertyName("page");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, GetBookingsQuery.MaxPageSize)
            .WithMessage($"El tamaño de página debe estar entre 1 y {GetBookingsQuery.MaxPageSize}.")
            .OverridePropertyName("pageSize");

        RuleFor(x => x.Sort)
            .Must(value => BookingSort.TryParse(value, out _))
            .WithMessage($"Ordenación no válida. Valores admitidos: {BookingSort.AllowedValues} (prefijo '-' para descendente).")
            .OverridePropertyName("sort");
    }
}
