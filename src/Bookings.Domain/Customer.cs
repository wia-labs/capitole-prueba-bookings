using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed record Customer
{
    public const int NameMaxLength = 100;

    public string Name { get; }

    public Email Email { get; }

    public Customer(string name, Email email)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("booking.customer_name_required", "El nombre del cliente es obligatorio.", field: "customer.name");
        }

        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainException(
                "booking.customer_name_too_long",
                $"El nombre del cliente no puede superar {NameMaxLength} caracteres.",
                field: "customer.name");
        }

        Name = trimmed;
        Email = email;
    }
}
