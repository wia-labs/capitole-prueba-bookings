namespace Bookings.Api.IntegrationTests;

internal static class HttpResponseExtensions
{
    /// <summary>Extrae el id de la reserva de la cabecera Location (la respuesta 201 no tiene cuerpo).</summary>
    public static Guid BookingIdFromLocation(this HttpResponseMessage response) =>
        Guid.Parse(response.Headers.Location!.OriginalString.Split('/')[^1]);
}
