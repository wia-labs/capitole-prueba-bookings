using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace Bookings.Infrastructure.Messaging;

public sealed class RabbitHealthCheck(IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                Uri = new Uri(configuration["RabbitMQ:Host"] ?? "amqp://localhost:5672/")
            };
            if (configuration["RabbitMQ:Username"] is { Length: > 0 } username)
            {
                factory.UserName = username;
                factory.Password = configuration["RabbitMQ:Password"] ?? string.Empty;
            }

            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("RabbitMQ no está disponible.", ex);
        }
    }
}
