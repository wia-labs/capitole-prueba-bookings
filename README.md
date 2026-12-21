# capitole-prueba-bookings

Microservicio de reservas con PostgreSQL y RabbitMQ. La solución actual utiliza .NET 10; el frontend aún no está implementado.

## Arranque local

1. Instalar Docker y el SDK de .NET 10. Copiar `.env.example` a `.env` en la raíz y sustituir las contraseñas de ejemplo. No guardar credenciales reales en Git.
2. Desde la raíz ejecutar `docker compose up -d postgres rabbitmq`.
3. Configurar en el entorno de la API `ConnectionStrings__Bookings` con la conexión a PostgreSQL y `RabbitMQ__Host` con la URI AMQP de RabbitMQ. El usuario y las contraseñas deben coincidir con `docker-compose.yml` y `.env`; el puerto local AMQP es 5672. En desarrollo `Database:MigrateOnStartup` aplica las migraciones; en otros entornos hay que aplicarlas antes de arrancar la API.
4. Ejecutar `dotnet run --project src\Bookings.Api`.
5. En otra terminal, configurar `ConnectionStrings__Notifications` con una conexión a PostgreSQL y `RabbitMQ__Host` con la misma URI AMQP, y ejecutar `dotnet run --project src\Bookings.Notifications.Worker`. El worker crea su propio esquema `notifications` y necesita permisos de creación de esquema y tabla al arrancar. Se puede utilizar la misma base de datos con una conexión independiente.

En PowerShell las variables se establecen con `$env:ConnectionStrings__Bookings = '<cadena de conexión>'` y `$env:RabbitMQ__Host = '<URI AMQP>'`; configurar también `ConnectionStrings__Notifications` para el worker. No incluir estas credenciales en el repositorio. La consola de RabbitMQ está en `http://localhost:15672`.

## Eventos de integración

Al confirmar o cancelar, el agregado registra un evento de dominio. El `BookingDomainEventHandler` de aplicación lo entrega al puerto de eventos; infraestructura crea `BookingConfirmedV1` o `BookingCancelledV1` y los guarda en `OutboxMessages` junto con la reserva en el único commit de la transacción. `BookingCreated` no genera evento de integración. Los contratos incluyen identificador de evento, fecha UTC, correlación, reserva, recurso, intervalo y correo; el evento de cancelación añade el motivo. `X-Correlation-Id` se propaga al contrato y al log del worker.

El publicador consulta la outbox cada dos segundos, bloquea una fila con `FOR UPDATE SKIP LOCKED` y la marca procesada solo después de publicar mediante MassTransit con confirmación del broker. Polly reintenta tres veces con espera exponencial; si sigue fallando, conserva la fila y vuelve a intentar después de cinco segundos. La API puede confirmar con RabbitMQ caído. La publicación es **al menos una vez**: una caída después de publicar y antes de marcar la fila puede producir duplicados. No se garantiza el orden de entrega entre instancias.

### Trazas (OpenTelemetry)

El publicador corre en segundo plano, fuera de la petición HTTP, así que la outbox guarda el `traceparent` W3C de la petición en `OutboxMessages.TraceParent`. Al publicar, `OutboxPublisher` abre un span `outbox publish` (fuente `Bookings.Outbox`) con ese contexto como padre; el span de publicación de MassTransit y, vía cabeceras del mensaje, el de consumo del worker cuelgan de la misma traza. La API registra las fuentes `MassTransit` y `Bookings.Outbox`; el worker exporta `MassTransit` y `Npgsql` por OTLP (`OpenTelemetry:EnableOtlpExporter`, `OpenTelemetry:OtlpEndpoint`).

### Topología RabbitMQ

| Exchange durable | Tipo | Routing key | Destino |
| --- | --- | --- | --- |
| `bookings.confirmed.v1` | direct | `booking.confirmed` | `bookings.notifications` |
| `bookings.cancelled.v1` | direct | `booking.cancelled` | `bookings.notifications` |

El publicador declara antes de cada publicación los exchanges, el exchange fanout y la cola durable `bookings.notifications`, y sus bindings. Así la cola recibe eventos incluso si el worker aún no ha arrancado. Los exchanges son `topic`: las routing keys siguen el patrón `booking.<acción>`, por lo que otros consumidores pueden enlazarse con `booking.*` o `booking.confirmed` sin tocar el publicador. RabbitMQ no permite cambiar el tipo de un exchange existente: en un broker que ya tenía los exchanges como `direct`, hay que borrarlos (`bookings.confirmed.v1` y `bookings.cancelled.v1`) antes de arrancar. El worker usa esa misma cola y procesa ambos contratos. Polly reintenta tres veces el registro con espera exponencial; si persiste el error, MassTransit mueve el mensaje a la cola durable `bookings.notifications_error` (DLQ), junto con información de la excepción. MassTransit utiliza además `bookings.notifications_skipped` para mensajes sin consumidor. La inspección y el reenvío de mensajes fallidos son operaciones manuales.

El worker inserta la notificación simulada en `notifications.notifications`, con una clave primaria por `EventId`; las entregas repetidas no crean más filas. La inserción se confirma antes del ACK de RabbitMQ y se escribe un log estructurado cuando es nueva. Las tablas de outbox y notificaciones contienen correos y no tienen una política automática de retención: deben protegerse y limpiarse según las necesidades del despliegue.

## Pruebas

Ejecutar `dotnet test` desde la raíz y `dotnet format --verify-no-changes`. Las pruebas de integración requieren Docker; se omiten cuando no está disponible, salvo si se establece `TESTCONTAINERS_REQUIRED=true`. La prueba de eventos utiliza PostgreSQL y RabbitMQ reales y comprueba recuperación del broker, outbox, correlación, deduplicación y DLQ.
