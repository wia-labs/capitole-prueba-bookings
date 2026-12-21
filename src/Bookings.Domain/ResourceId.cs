using Bookings.Domain.Common;

namespace Bookings.Domain;

public readonly record struct ResourceId
{
    public const int MaxLength = 100;

    public string Value { get; }

    public ResourceId(string value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("booking.resource_required", "El recurso es obligatorio.", field: "resourceId");
        }

        if (trimmed.Length > MaxLength)
        {
            throw new DomainException("booking.resource_too_long", $"El recurso no puede superar {MaxLength} caracteres.", field: "resourceId");
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}
