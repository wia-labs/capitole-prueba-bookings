# 0003 - Errores de dominio, mediator y persistencia del alta de reservas

## Contexto

`POST /api/bookings` es el primer caso de uso. Hay que decidir cómo se señalan los errores, qué mediator se usa y cómo se persiste.

## Decisiones

- **Excepciones de dominio** (`DomainException` con `Code`, `Kind` y `Field`) en lugar de un tipo `Result`. Mantiene el agregado y los value objects simples y el handler lineal. La API las traduce a `ProblemDetails` con la extensión `code`: `Validation` → 400, `Conflict` → 409, `InvalidState` → 422.
- **Validación en dos niveles.** `ValidationBehavior` (FluentValidation) devuelve todos los errores por campo en un 400 (`code = validation.failed`); el dominio mantiene sus invariantes como última barrera. Las claves de `errors` coinciden con los campos de la petición (`start`, `end`, `customer.email`…).
- **MediatR 12.5.0**, última versión con licencia Apache 2.0 (desde la 13 es de pago). Se fija esa versión a propósito.
- **EF Core + PostgreSQL** con migraciones; los value objects se mapean con conversiones y `OwnsOne`. Las fechas se persisten en `timestamptz` (UTC). `BookingsDbContext` implementa `IUnitOfWork`: un único commit por command.
- **Migraciones al arrancar** solo si `Database:MigrateOnStartup` es `true` (Development y tests).
- **CorrelationId**: middleware que acepta `X-Correlation-Id` (corto y seguro) o genera uno, lo devuelve en la respuesta, lo añade al scope de logs, a la traza y a los `ProblemDetails`.

## Pendiente

- Health check de RabbitMQ y propagación del `CorrelationId` a mensajes y Worker: dependen de la Outbox y del broker, que aún no existen.
