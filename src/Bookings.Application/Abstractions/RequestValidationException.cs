namespace Bookings.Application.Abstractions;

// Se lanza cuando la petición no supera la validación; Errors se indexa por campo.
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("Se han producido uno o más errores de validación.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
