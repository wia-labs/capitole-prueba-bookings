using Bookings.Notifications.Worker;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

var telemetry = builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        builder.Configuration["OpenTelemetry:ServiceName"] ?? "bookings-notifications-worker"))
    .WithTracing(tracing => tracing.AddSource("MassTransit", "Npgsql"))
    .WithLogging();

if (builder.Configuration.GetValue<bool>("OpenTelemetry:EnableOtlpExporter"))
{
    var endpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:4317";
    telemetry.UseOtlpExporter(OpenTelemetry.Exporter.OtlpExportProtocol.Grpc, new Uri(endpoint));
}

builder.Services.AddNotifications(builder.Configuration);

var host = builder.Build();
host.Run();
