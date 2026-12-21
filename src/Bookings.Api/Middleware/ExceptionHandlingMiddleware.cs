using Bookings.Application.Exceptions;
using Bookings.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Middleware
{

    public class ExceptionHandlingMiddleware
    {

        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception exception)
            {
                _logger.Log(
                    exception is DomainException or ConcurrencyException ? LogLevel.Warning : LogLevel.Error,
                    exception,
                    "Ocurrio una exception: {Message}",
                    exception.Message);
                var exceptionDetails = GetExceptionDetails(exception);
                var problemDetails = new ProblemDetails
                {
                    Status = exceptionDetails.Status,
                    Type = exceptionDetails.Type,
                    Title = exceptionDetails.Title,
                    Detail = exceptionDetails.Detail
                };

                if (exceptionDetails.Code is not null)
                {
                    problemDetails.Extensions["code"] = exceptionDetails.Code;
                }

                if (exceptionDetails.Errors is not null)
                {
                    problemDetails.Extensions["errors"] = exceptionDetails.Errors;
                }

                context.Response.StatusCode = exceptionDetails.Status;

                await context.Response.WriteAsJsonAsync(problemDetails, options: null, contentType: "application/problem+json");

            }
        }

        private static ExceptionDetails GetExceptionDetails(Exception exception)
        {
            return exception switch
            {
                ValidationException validationException => new ExceptionDetails(
                    StatusCodes.Status400BadRequest,
                    "ValidationFailure",
                    "Validacion de Error",
                    "han ocurrido uno o mas errores de validacion",
                    validationException.Errors
                ),
                DomainException domainException => new ExceptionDetails(
                    domainException.Kind switch
                    {
                        DomainErrorKind.Conflict => StatusCodes.Status409Conflict,
                        DomainErrorKind.InvalidState => StatusCodes.Status422UnprocessableEntity,
                        _ => StatusCodes.Status400BadRequest,
                    },
                    "DomainError",
                    "Regla de negocio incumplida",
                    domainException.Message,
                    null,
                    domainException.Code
                ),
                ConcurrencyException => new ExceptionDetails(
                    StatusCodes.Status409Conflict,
                    "ConcurrencyConflict",
                    "Conflicto de concurrencia",
                    "La reserva fue modificada por otra operación. Reintenta la petición.",
                    null,
                    "booking.concurrency_conflict"
                ),
                _ => new ExceptionDetails(
                    StatusCodes.Status500InternalServerError,
                    "ServerError",
                    "Error de Servidor",
                    "Un inesperado error a ocurrido en la App",
                    null
                )

            };
        }


        internal record ExceptionDetails(
            int Status,
            string Type,
            string Title,
            string Detail,
            IEnumerable<object>? Errors,
            string? Code = null
        );

    }
}
