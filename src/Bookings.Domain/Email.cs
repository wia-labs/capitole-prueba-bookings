using System.Net.Mail;
using Bookings.Domain.Common;

namespace Bookings.Domain;

public readonly record struct Email
{
    public const int MaxLength = 254;

    public string Value { get; }

    public Email(string value)
    {
        if (!IsValid(value))
        {
            throw new DomainException("booking.invalid_email", "El email no tiene un formato válido.", field: "customer.email");
        }

        Value = value.Trim();
    }

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > MaxLength || !MailAddress.TryCreate(trimmed, out var address))
        {
            return false;
        }

        // MailAddress acepta "Nombre <a@b.c>" y direcciones sin dominio con punto: se exige la forma simple.
        return address.Address == trimmed && address.Host.Contains('.');
    }

    public override string ToString() => Value;
}
