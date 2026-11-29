using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bookings.Domain;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class CreateBookingTests(ApiFixture fixture)
{
    private HttpClient Client() => fixture.Factory!.CreateClient();

    private static object ValidBody(DateTimeOffset? start = null)
    {
        var from = start ?? DateTimeOffset.UtcNow.AddDays(1);
        return new
        {
            resourceId = "Room-A",
            customer = new { name = "Ana", email = "ana@example.com" },
            start = from,
            end = from.AddHours(1),
        };
    }

    [DockerFact]
    public async Task Post_ConDatosValidos_Devuelve201ConLocationYReservaPendiente()
    {
        var response = await Client().PostAsJsonAsync("/api/bookings", ValidBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetGuid();
        Assert.Equal($"/api/bookings/{id}", response.Headers.Location!.OriginalString);
        Assert.Equal("Pending", body.RootElement.GetProperty("status").GetString());
        Assert.Equal("Room-A", body.RootElement.GetProperty("resourceId").GetString());

        await using var scope = fixture.Factory!.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
        var saved = await context.Bookings.AsNoTracking().SingleAsync(b => b.Id == new BookingId(id));
        Assert.Equal(BookingStatus.Pending, saved.Status);
        Assert.Equal("ana@example.com", saved.Customer.Email.Value);
        Assert.Equal(TimeSpan.Zero, saved.Period.Start.Offset);
    }

    [DockerFact]
    public async Task Post_ConOffsetEnLasFechas_DevuelveElMismoInstante()
    {
        var start = DateTimeOffset.UtcNow.AddDays(2).ToOffset(TimeSpan.FromHours(-3));

        var response = await Client().PostAsJsonAsync("/api/bookings", ValidBody(start));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(start, body.RootElement.GetProperty("start").GetDateTimeOffset());
    }

    [DockerFact]
    public async Task Post_ConInicioEnElPasadoYFinAnterior_Devuelve400ConErroresPorCampo()
    {
        var past = DateTimeOffset.UtcNow.AddDays(-1);
        var response = await Client().PostAsJsonAsync("/api/bookings", new
        {
            resourceId = "Room-A",
            customer = new { name = "Ana", email = "no-es-un-email" },
            start = past,
            end = past.AddHours(-1),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation.failed", body.RootElement.GetProperty("code").GetString());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("start", out _));
        Assert.True(errors.TryGetProperty("end", out _));
        Assert.True(errors.TryGetProperty("customer.email", out _));
    }

    [DockerFact]
    public async Task Post_SinDatos_Devuelve400ConErroresPorCampo()
    {
        var response = await Client().PostAsJsonAsync("/api/bookings", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation.failed", body.RootElement.GetProperty("code").GetString());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("resourceId", out _));
        Assert.True(errors.TryGetProperty("customer.name", out _));
    }

    [DockerFact]
    public async Task Post_ConFechaMalFormada_Devuelve400ProblemDetails()
    {
        var content = new StringContent(
            """{"resourceId":"Room-A","customer":{"name":"Ana","email":"ana@example.com"},"start":"manana","end":"x"}""",
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await Client().PostAsync("/api/bookings", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation.failed", body.RootElement.GetProperty("code").GetString());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("start", out _));
    }

    [DockerFact]
    public async Task Post_DevuelveElCorrelationIdRecibido()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings") { Content = JsonContent.Create(ValidBody()) };
        request.Headers.Add("X-Correlation-Id", "test-correlation-123");

        var response = await Client().SendAsync(request);

        Assert.Equal("test-correlation-123", Assert.Single(response.Headers.GetValues("X-Correlation-Id")));
    }

    [DockerFact]
    public async Task Post_ConError_IncluyeElCorrelationIdEnElProblemDetails()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings") { Content = JsonContent.Create(new { }) };
        request.Headers.Add("X-Correlation-Id", "test-correlation-456");

        var response = await Client().SendAsync(request);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("test-correlation-456", body.RootElement.GetProperty("correlationId").GetString());
    }

    [DockerFact]
    public async Task Health_ConLaBaseDeDatosDisponible_Devuelve200()
    {
        var response = await Client().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
