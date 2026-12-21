using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Bookings.Contracts;
using Bookings.Infrastructure;
using Bookings.Infrastructure.Messaging;
using Bookings.Notifications.Worker;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Bookings.Api.IntegrationTests.Controllers;

public sealed class IntegrationEventsTests
{
    [DockerFact]
    public async Task ConfirmarYCancelar_PublicaAunqueElWorkerArranqueDespues_YDeduplica()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17.12-alpine").Build();
        await using var rabbit = new RabbitMqBuilder("rabbitmq:4.4.1-management-alpine").Build();
        await Task.WhenAll(postgres.StartAsync(), rabbit.StartAsync());

        var publishTraces = new System.Collections.Concurrent.ConcurrentBag<(string Source, ActivityTraceId TraceId)>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is MessagingTelemetry.OutboxSourceName or MessagingTelemetry.MassTransitSourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = activity => publishTraces.Add((activity.Source.Name, activity.TraceId))
        };
        ActivitySource.AddActivityListener(listener);

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Bookings", postgres.GetConnectionString());
            builder.UseSetting("RabbitMQ:Host", rabbit.GetConnectionString());
            builder.UseSetting("RabbitMQ:Username", RabbitMqBuilder.DefaultUsername);
            builder.UseSetting("RabbitMQ:Password", RabbitMqBuilder.DefaultPassword);
            builder.UseSetting("OpenTelemetry:EnableOtlpExporter", "false");
        });
        await factory.Services.MigrateDatabaseAsync();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "test-correlation");
        var start = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).AddDays(7);
        var resource = $"Room-{Guid.NewGuid():N}";
        async Task<Guid> CreateBooking()
        {
            var response = await client.PostAsJsonAsync("/api/bookings", new
            {
                resourceId = resource,
                customer = new { name = "Ana", email = "ana@example.com" },
                start,
                end = start.AddHours(1)
            });
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<Guid>();
        }

        var first = await CreateBooking();
        var overlapping = await CreateBooking();
        Assert.Equal(0, (await rabbit.ExecAsync(["rabbitmqctl", "stop_app"])).ExitCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/bookings/{first}/confirm", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/bookings/{overlapping}/confirm", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/bookings/{first}/cancel", new { reason = "Cambio" })).StatusCode);
        Assert.Equal(2, await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM \"OutboxMessages\" WHERE \"ProcessedAtUtc\" IS NULL"));
        await WaitUntilAsync(async () =>
        {
            using var response = await client.GetAsync("/health");
            return response.StatusCode == HttpStatusCode.ServiceUnavailable;
        });
        Assert.Equal(0, (await rabbit.ExecAsync(["rabbitmqctl", "start_app"])).ExitCode);

        await WaitUntilAsync(async () => await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM \"OutboxMessages\" WHERE \"ProcessedAtUtc\" IS NOT NULL") == 2);
        Assert.Equal(2, await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM \"OutboxMessages\""));

        // El span de MassTransit debe colgar de la traza de la petición HTTP que generó el mensaje.
        var storedTraceIds = new List<ActivityTraceId>();
        await using (var traceConnection = new NpgsqlConnection(postgres.GetConnectionString()))
        {
            await traceConnection.OpenAsync();
            await using var traceCommand = new NpgsqlCommand("SELECT \"TraceParent\" FROM \"OutboxMessages\"", traceConnection);
            await using var traceReader = await traceCommand.ExecuteReaderAsync();
            while (await traceReader.ReadAsync())
            {
                Assert.False(traceReader.IsDBNull(0));
                storedTraceIds.Add(ActivityContext.Parse(traceReader.GetString(0), null).TraceId);
            }
        }

        Assert.Equal(2, storedTraceIds.Count);
        foreach (var traceId in storedTraceIds)
        {
            Assert.Contains(publishTraces, trace => trace.Source == MessagingTelemetry.OutboxSourceName && trace.TraceId == traceId);
            Assert.Contains(publishTraces, trace => trace.Source == MessagingTelemetry.MassTransitSourceName && trace.TraceId == traceId);
        }

        var hostBuilder = Host.CreateApplicationBuilder();
        hostBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Notifications"] = postgres.GetConnectionString(),
            ["RabbitMQ:Host"] = rabbit.GetConnectionString(),
            ["RabbitMQ:Username"] = RabbitMqBuilder.DefaultUsername,
            ["RabbitMQ:Password"] = RabbitMqBuilder.DefaultPassword
        });
        hostBuilder.Services.AddNotifications(hostBuilder.Configuration);
        using var worker = hostBuilder.Build();
        await worker.StartAsync();
        try
        {
            await WaitUntilAsync(async () => await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM notifications") == 2);
            await using var connection = new NpgsqlConnection(postgres.GetConnectionString());
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand("SELECT event_id, payload::text FROM notifications WHERE event_type = 'BookingConfirmedV1'", connection);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            var original = System.Text.Json.JsonSerializer.Deserialize<BookingConfirmedV1>(reader.GetString(1))!;
            Assert.Equal(first, original.BookingId);
            Assert.Equal("test-correlation", original.CorrelationId);
            Assert.Equal("ana@example.com", original.CustomerEmail);
            Assert.Equal(resource, original.ResourceId);
            Assert.Equal(start, original.Start);
            Assert.Equal(start.AddHours(1), original.End);
            Assert.NotEqual(Guid.Empty, original.EventId);
            Assert.Equal(reader.GetGuid(0), original.EventId);
            await reader.DisposeAsync();

            command.CommandText = "SELECT payload::text FROM notifications WHERE event_type = 'BookingCancelledV1'";
            var cancelled = System.Text.Json.JsonSerializer.Deserialize<BookingCancelledV1>((string)(await command.ExecuteScalarAsync())!)!;
            Assert.Equal(first, cancelled.BookingId);
            Assert.Equal("Cambio", cancelled.Reason);
            Assert.Equal("test-correlation", cancelled.CorrelationId);

            var publisher = worker.Services.GetRequiredService<IPublishEndpoint>();
            await publisher.Publish(original, context => context.SetRoutingKey(BookingMessagingTopology.ConfirmedRoutingKey));
            await Task.Delay(TimeSpan.FromSeconds(3));
            Assert.Equal(2, await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM notifications"));

            var rabbitFactory = new ConnectionFactory { Uri = new Uri(rabbit.GetConnectionString()) };
            await using var rabbitConnection = await rabbitFactory.CreateConnectionAsync();
            await using var channel = await rabbitConnection.CreateChannelAsync();
            var errorQueue = $"{BookingMessagingTopology.NotificationsQueue}_error";
            await channel.QueueDeclareAsync(errorQueue, durable: true, exclusive: false, autoDelete: false);
            var invalid = original with { EventId = Guid.NewGuid(), CorrelationId = null! };
            await publisher.Publish(invalid, context => context.SetRoutingKey(BookingMessagingTopology.ConfirmedRoutingKey));
            await WaitUntilAsync(async () => (await channel.QueueDeclarePassiveAsync(errorQueue)).MessageCount == 1);
            Assert.Equal(2, await ScalarAsync(postgres.GetConnectionString(), "SELECT count(*) FROM notifications"));
        }
        finally
        {
            await worker.StopAsync();
        }
    }

    private static async Task<long> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        while (!await condition())
        {
            await Task.Delay(250, timeout.Token);
        }
    }
}
