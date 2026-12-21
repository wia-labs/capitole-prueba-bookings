namespace Bookings.Domain.Common;

public enum DomainErrorKind
{
    Validation,
    Conflict,
    InvalidState,
}

public class DomainException(string code, string message, DomainErrorKind kind = DomainErrorKind.Validation, string? field = null)
    : Exception(message)
{
    public string Code { get; } = code;

    public DomainErrorKind Kind { get; } = kind;

    // Campo de la petición al que se asocia el error, si aplica.
    public string? Field { get; } = field;
}
