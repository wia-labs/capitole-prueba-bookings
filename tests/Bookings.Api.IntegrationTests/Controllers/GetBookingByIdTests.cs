using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookings.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class GetBookingByIdTests(ApiFixture fixture)
{
    private HttpClient Client() => fixture.Factory!.CreateClient();

    [DockerFact]
    public async Task Get_ConReservaExistente_Devuelve200ConElDetalle()
    {
        var client = Client();
        var start = DateTimeOffset.UtcNow.AddDays(3);
        var created = await client.PostAsJsonAsync("/api/bookings", new
        {
            resourceId = "Room-Detalle",
            customer = new { name = "Ana", email = "ana@example.com" },
            start,
            end = start.AddHours(1),
        });
        var id = await created.Content.ReadFromJsonAsync<Guid>();

        var response = await client.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(id, root.GetProperty("id").GetGuid());
        Assert.Equal("Room-Detalle", root.GetProperty("resourceId").GetString());
        Assert.Equal("Pending", root.GetProperty("status").GetString());
        Assert.Equal("Ana", root.GetProperty("customer").GetProperty("name").GetString());
        Assert.Equal("ana@example.com", root.GetProperty("customer").GetProperty("email").GetString());
        Assert.Equal(start.AddHours(1).ToUniversalTime(), root.GetProperty("end").GetDateTimeOffset().ToUniversalTime(), TimeSpan.FromMilliseconds(1));
    }

    [DockerFact]
    public async Task Get_ConReservaInexistente_Devuelve404ConCodigo()
    {
        var response = await Client().GetAsync($"/api/bookings/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("booking.not_found", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
    }

    [DockerFact]
    public async Task Get_ConIdVacio_Devuelve404()
    {
        var response = await Client().GetAsync($"/api/bookings/{Guid.Empty}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [DockerFact]
    public async Task Get_ConIdMalFormado_Devuelve404()
    {
        var response = await Client().GetAsync("/api/bookings/no-es-un-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
