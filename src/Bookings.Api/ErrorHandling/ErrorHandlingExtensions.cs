using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.ErrorHandling;

public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            problem.Extensions.TryAdd("code", $"http.{problem.Status ?? context.HttpContext.Response.StatusCode}");
            if (context.HttpContext.Items[Correlation.CorrelationIdMiddleware.ItemKey] is string correlationId)
            {
                problem.Extensions["correlationId"] = correlationId;
            }
        });

        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
        {
            // Errores de binding (JSON mal formado, fechas no parseables…) con claves "$.campo" o "Campo".
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => ToFieldName(e.Key),
                    e => e.Value!.Errors.Select(x => string.IsNullOrEmpty(x.ErrorMessage) ? "El valor no es válido." : x.ErrorMessage).ToArray());

            return new ObjectResult(ProblemDetailsExceptionHandler.ValidationProblem(errors))
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" },
            };
        });

        return services;
    }

    private static string ToFieldName(string key)
    {
        var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
        return string.Join('.', name.Split('.').Select(part => part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
    }
}
