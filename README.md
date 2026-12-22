# capitole-prueba-bookings

Microservicio de reservas con PostgreSQL y RabbitMQ. La solución actual utiliza .NET 10; el frontend aún no está implementado.

## Arranque con Docker Compose

1. Instalar Docker Desktop. Copiar `.env.example` a `.env` en la raíz y sustituir las contraseñas de ejemplo por valores locales; para PostgreSQL se permiten letras y números. No guardar credenciales reales en Git.
2. Desde la raíz ejecutar `docker compose up --build -d`. Compose construye y arranca la API, el Worker, PostgreSQL, RabbitMQ y los servicios de observabilidad. La API aplica las migraciones al iniciar; el Worker prepara su esquema `notifications`.
3. Abrir Swagger en `http://localhost:8080/swagger` o el health check en `http://localhost:8080/health`. 
   RabbitMQ management: `http://localhost:15672`; 
   pgAdmin: `http://localhost:5050`; 
   Seq: `http://localhost:5341`; (Aplicación de logging) 
   Zipkin: `http://localhost:9411`.(Aplicación de Tracing)
   

Consultar estado con `docker compose ps` y logs con `docker compose logs -f api worker`. Para detener los servicios sin borrar datos: `docker compose down`. Los datos persisten en volúmenes; `docker compose down -v` también los elimina.

## Eventos de integración

Al confirmar o cancelar, el agregado registra un evento de dominio. El `BookingDomainEventHandler` de aplicación lo entrega al puerto de eventos; infraestructura crea `BookingConfirmedV1` o `BookingCancelledV1` y los guarda en `OutboxMessages` junto con la reserva en el único commit de la transacción. `BookingCreated` no genera evento de integración. Los contratos incluyen identificador de evento, fecha UTC, correlación, reserva, recurso, intervalo y correo; el evento de cancelación añade el motivo. `X-Correlation-Id` se propaga al contrato y al log del worker.

El publicador consulta la outbox cada dos segundos, bloquea una fila con `FOR UPDATE SKIP LOCKED` y la marca procesada solo después de publicar mediante MassTransit con confirmación del broker. Polly reintenta tres veces con espera exponencial; si sigue fallando, conserva la fila y vuelve a intentar después de cinco segundos. La API puede confirmar con RabbitMQ caído. La publicación es **al menos una vez**: una caída después de publicar y antes de marcar la fila puede producir duplicados. No se garantiza el orden de entrega entre instancias.

### Trazas (OpenTelemetry)

El publicador corre en segundo plano, fuera de la petición HTTP, así que la outbox guarda el `traceparent` W3C de la petición en `OutboxMessages.TraceParent`. Al publicar, `OutboxPublisher` abre un span `outbox publish` (fuente `Bookings.Outbox`) con ese contexto como padre; el span de publicación de MassTransit y, vía cabeceras del mensaje, el de consumo del worker cuelgan de la misma traza. La API registra las fuentes `MassTransit` y `Bookings.Outbox`; el worker exporta `MassTransit` y `Npgsql` por OTLP (`OpenTelemetry:EnableOtlpExporter`, `OpenTelemetry:OtlpEndpoint`).

### Topología RabbitMQ

| Exchange durable | Tipo | Routing key | Destino |
| --- | --- | --- | --- |
| `bookings.events` | topic | `booking.confirmed.v1` | `bookings.all.v1` |
| `bookings.events` | topic | `booking.cancelled.v1` | `bookings.all.v1` |
| `bookings.dlx` | direct | `booking.failed` | `bookings.dlq` |


El worker inserta la notificación simulada en `notifications`, con una clave primaria por `EventId`; las entregas repetidas no crean más filas. La inserción se confirma antes del ACK de RabbitMQ y se escribe un log estructurado cuando es nueva. Las tablas de outbox y notificaciones contienen correos y no tienen una política automática de retención: deben protegerse y limpiarse según las necesidades del despliegue.

## Pruebas

Ejecutar `dotnet test` desde la raíz y `dotnet format --verify-no-changes`. Las pruebas de integración requieren Docker; se omiten cuando no está disponible, salvo si se establece `TESTCONTAINERS_REQUIRED=true`. La prueba de eventos utiliza PostgreSQL y RabbitMQ reales y comprueba recuperación del broker, outbox, correlación, deduplicación y DLQ.
