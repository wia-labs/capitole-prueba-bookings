# 0006 - Confirmar y cancelar reservas, y concurrencia

## Contexto

F3 y F4: `POST /api/bookings/{id}/confirm` (`200` · `404` · `409` solape · `422` transición inválida) y `POST /api/bookings/{id}/cancel` (`200` · `404` · `422`). Dos confirmaciones simultáneas de reservas solapadas no pueden acabar ambas en `Confirmed`.

## Decisiones

- **Reglas en el agregado**: `Booking.Confirm(overlapsConfirmedBooking, now)` y `Booking.Cancel(reason, now)`. Solo `Pending → Confirmed | Cancelled` y `Confirmed → Cancelled` son válidas; el resto lanza `booking.invalid_transition` (`InvalidState`). En `Confirm` la transición se comprueba antes que el solape, de modo que confirmar una cancelada es siempre 422. El solape lanza `booking.overlap` (`Conflict`). Cada cambio registra `BookingConfirmed` o `BookingCancelled` (con periodo, email del cliente y motivo) para el futuro handler que los traducirá a eventos de integración.
- **Solape como Specification**: `ConfirmedOverlappingBookingSpec(resourceId, range, excludeId)` es un `Expression<Func<Booking, bool>>` (`Status == Confirmed`, mismo recurso, distinto id y `Start < other.End && other.Start < End`, semiabierto). El handler la evalúa con `IBookingRepository.AnyAsync(spec)` en base de datos y pasa el resultado al agregado; nunca se cargan reservas en memoria.
- **Concurrencia: bloqueo consultivo por recurso.** Con la concurrencia optimista (`xmin`) no basta: dos reservas distintas son filas distintas y ninguna colisiona. `ConfirmBookingHandler` llama a `LockResourceAsync`, que ejecuta `pg_advisory_xact_lock(hashtext(resource_id))` dentro de la transacción abierta por `TransactionBehavior`. Las confirmaciones del mismo recurso se serializan hasta el commit; la segunda ve la primera ya confirmada (READ COMMITTED reevalúa la consulta tras obtener el bloqueo) y recibe 409. Recursos distintos no se bloquean entre sí. Se descartó el aislamiento serializable (reintentos y más coste) y una restricción de exclusión (`btree_gist` y migración manual). La concurrencia optimista sigue protegiendo la misma reserva (confirmar y cancelar a la vez): `ConcurrencyException` → 409 `booking.concurrency_conflict`.
- **Traducción de errores** en `ExceptionHandlingMiddleware`: `DomainErrorKind.Validation` → 400, `Conflict` → 409, `InvalidState` → 422, siempre con la extensión `code`. Las respuestas del middleware pasan a `application/problem+json`.
- **No encontrada**: el handler devuelve `Result.Failure` con `booking.not_found` y el controlador responde 404 con `code`.
- **Respuesta 200**: sin cuerpo. El cliente consulta `GET /api/bookings/{id}` para ver el estado actualizado. Los errores (`404`, `409`, `422`) mantienen ProblemDetails.
- **Cancelar**: el motivo es opcional (cuerpo opcional `{ "reason": "..." }`, máx. 500 caracteres, validado con FluentValidation y en el dominio).

## Pendiente

- Los eventos de dominio aún no se traducen a eventos de integración ni se guardan en la Outbox (F6): el despacho en `BookingsDbContext` sigue siendo un marcador.
