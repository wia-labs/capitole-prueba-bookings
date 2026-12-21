using System.Diagnostics;
using Bookings.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace Bookings.Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var started = Stopwatch.GetTimestamp();
        logger.LogInformation("Procesando {RequestName}", name);

        try
        {
            var response = await next(cancellationToken);
            logger.LogInformation("{RequestName} procesado en {ElapsedMs} ms", name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return response;
        }
        catch (Exception ex)
        {
            // Los errores de negocio y de validación son esperables: no se registran como fallo del sistema.
            logger.LogWarning(
                "{RequestName} terminó con {ExceptionType} tras {ElapsedMs} ms",
                name,
                ex.GetType().Name,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            throw;
        }
    }
}
