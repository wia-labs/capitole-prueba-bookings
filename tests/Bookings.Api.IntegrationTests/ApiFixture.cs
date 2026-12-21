using Bookings.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Bookings.Api.IntegrationTests;

public sealed class ApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private RabbitMqContainer? _rabbit;

    public WebApplicationFactory<Program>? Factory { get; private set; }

    public async Task InitializeAsync()
    {
        if (DockerAvailability.ShouldSkip)
        {
            return;
        }

        _postgres = new PostgreSqlBuilder("postgres:17.12-alpine").Build();
        _rabbit = new RabbitMqBuilder("rabbitmq:4.4.1-management-alpine").Build();
        await Task.WhenAll(_postgres.StartAsync(), _rabbit.StartAsync());

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Bookings", _postgres.GetConnectionString());
            builder.UseSetting("RabbitMQ:Host", _rabbit.GetConnectionString());
            builder.UseSetting("RabbitMQ:Username", RabbitMqBuilder.DefaultUsername);
            builder.UseSetting("RabbitMQ:Password", RabbitMqBuilder.DefaultPassword);
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("OpenTelemetry:EnableOtlpExporter", "false");
        });

        // La API ya no migra al arrancar: el esquema se aplica aquí.
        await Factory.Services.MigrateDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }

        if (_rabbit is not null)
        {
            await _rabbit.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
