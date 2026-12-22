using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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

    private static string[] ErrorProperties(JsonDocument body) =>
        body.RootElement.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("propertyName").GetString()!).ToArray();

    [DockerFact]
    public async Task Post_ConDatosValidos_Devuelve201ConLocationYSinCuerpo()
    {
        var response = await Client().PostAsJsonAsync("/api/bookings", ValidBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        var id = response.BookingIdFromLocation();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/api/bookings/{id}", response.Headers.Location!.OriginalString);
    }

    [DockerFact]
    public async Task Post_ConOffsetEnLasFechas_Devuelve201()
    {
        var start = DateTimeOffset.UtcNow.AddDays(2).ToOffset(TimeSpan.FromHours(-3));

        var response = await Client().PostAsJsonAsync("/api/bookings", ValidBody(start));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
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
        Assert.Equal("ValidationFailure", body.RootElement.GetProperty("type").GetString());
        var errors = ErrorProperties(body);
        Assert.Contains("start", errors);
        Assert.Contains("end", errors);
        Assert.Contains("customer.email", errors);
    }

    [DockerFact]
    public async Task Post_SinDatos_Devuelve400ConErroresPorCampo()
    {
        var response = await Client().PostAsJsonAsync("/api/bookings", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ValidationFailure", body.RootElement.GetProperty("type").GetString());
        var errors = ErrorProperties(body);
        Assert.Contains("resourceId", errors);
        Assert.Contains("customer.name", errors);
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
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(body.RootElement.GetProperty("errors").EnumerateObject(), e => e.Name.EndsWith("start"));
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
    public async Task Post_ConError_DevuelveElCorrelationIdRecibidoEnLaCabecera()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings") { Content = JsonContent.Create(new { }) };
        request.Headers.Add("X-Correlation-Id", "test-correlation-456");

        var response = await Client().SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("test-correlation-456", Assert.Single(response.Headers.GetValues("X-Correlation-Id")));
    }

    [DockerFact]
    public async Task Health_ConBaseDeDatosYBrokerDisponibles_Devuelve200()
    {
        using var client = Client();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        HttpResponseMessage response;
        do
        {
            response = await client.GetAsync("/health", timeout.Token);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                break;
            }
            response.Dispose();
            await Task.Delay(250, timeout.Token);
        }
        while (true);

        using (response)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
