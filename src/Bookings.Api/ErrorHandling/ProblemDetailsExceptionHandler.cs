using System.Diagnostics;
using Bookings.Application.Abstractions;
using Bookings.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.ErrorHandling;

public sealed class ProblemDetailsExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<ProblemDetailsExceptionHandler> logger)
    : IExceptionHandler
{
    public const string ValidationCode = "validation.failed";
    public const string InternalErrorCode = "internal_error";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            RequestValidationException validation => ValidationProblem(validation.Errors),
            DomainException domain => FromDomain(domain),
            _ => null,
        };

        if (problem is null)
        {
            logger.LogError(exception, "Error no controlado procesando {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Error interno del servidor.",
                Extensions = { ["code"] = InternalErrorCode },
            };
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    public static ValidationProblemDetails ValidationProblem(IEnumerable<KeyValuePair<string, string[]>> errors) =>
        new(errors.ToDictionary(e => e.Key, e => e.Value))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "La petición no es válida.",
            Extensions = { ["code"] = ValidationCode },
        };

    private static ProblemDetails FromDomain(DomainException exception)
    {
        var status = exception.Kind switch
        {
            DomainErrorKind.Validation => StatusCodes.Status400BadRequest,
            DomainErrorKind.Conflict => StatusCodes.Status409Conflict,
            DomainErrorKind.InvalidState => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        };

        ProblemDetails problem = exception.Kind == DomainErrorKind.Validation && exception.Field is not null
            ? new ValidationProblemDetails(new Dictionary<string, string[]> { [exception.Field] = [exception.Message] })
            : new ProblemDetails { Detail = exception.Message };

        problem.Status = status;
        problem.Title = exception.Kind == DomainErrorKind.Validation ? "La petición no es válida." : exception.Message;
        problem.Extensions["code"] = exception.Code;
        return problem;
    }
}
