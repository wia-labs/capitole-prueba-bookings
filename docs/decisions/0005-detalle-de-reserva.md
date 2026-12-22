# 0005 - Detalle de reserva (`GET /api/bookings/{id}`)

## Contexto

F5 necesita el detalle de una reserva en `/bookings/:id`; la API debe responder `200` o `404`.

## Decisiones

- **Query CQRS**: `GetBookingByIdQuery` → `Result<BookingDto>`. Lee por el puerto `IBookingReadStore.GetByIdAsync` (`AsNoTracking()` y proyección al DTO), sin cargar el agregado.
- **404 con `ProblemDetails`**: si no existe, el handler devuelve `Result.Failure` con `booking.not_found` (`BookingErrors`) y el endpoint lo traduce a `404` con la extensión `code`. No se usa una excepción porque es un resultado esperable de una consulta.
- **Id vacío o mal formado**: `Guid.Empty` devuelve `404` sin consultar la base de datos; una ruta que no es un GUID no coincide con `{id:guid}` y responde `404` por enrutado.
- **Location**: el `201` de `POST /api/bookings` (sin cuerpo) apunta a esta ruta (`/api/bookings/{id}`).
