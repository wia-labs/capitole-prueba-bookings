# 0004 - Listado de reservas (`GET /api/bookings`)

## Contexto

F2 pide listar reservas filtrando por recurso y rango de fechas, con paginación y ordenación en servidor.

## Decisiones

- **Query CQRS**: `GetBookingsQuery` → `Result<PagedResult<BookingDto>>`. Devuelve read models, nunca entidades. La respuesta es `{ items, page, pageSize, totalCount }`.
- **Filtros como Specification**: `BookingsFilterSpec` (Domain) expone un `Expression<Func<Booking, bool>>` que EF traduce a SQL; no se cargan reservas en memoria. Se compone solo con las condiciones presentes para que el SQL use los índices.
- **Intersección semiabierta**: una reserva entra si `End > from` y `Start < to`. Las adyacentes (termina en `from` o empieza en `to`) quedan fuera, igual que en la regla de solape. `from` y `to` son opcionales y se normalizan a UTC.
- **Puerto de lectura** `IBookingReadStore` (Application), implementado en Infrastructure con `AsNoTracking()` y proyección al DTO. No expone `IQueryable` y no pasa por `IBookingRepository`, que queda orientado al agregado.
- **Ordenación**: `sort=campo` (ascendente) o `sort=-campo` (descendente); campos `start` (por defecto), `end`, `createdAt`, `resourceId` y `status`. Se desempata por `Id` para que la paginación sea estable.
- **Paginación**: `page` desde 1 (por defecto 1) y `pageSize` entre 1 y 100 (por defecto 20). Una página fuera de rango devuelve `items` vacío con el `totalCount` real.
- **Validación**: `ValidationBehavior` se aplica también a las queries (ya no exige `IBaseCommand`); los errores por campo (`page`, `pageSize`, `sort`, `to`, `resourceId`) salen en un 400. `TransactionBehavior` sigue limitado a los commands.
