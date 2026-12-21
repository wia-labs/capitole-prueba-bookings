using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookings.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class CancelBookingTests(ApiFixture fixture)
{
    private HttpClient Client() => fixture.Factory!.CreateClient();

    private async Task<Guid> CreateAsync()
    {
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var response = await Client().PostAsJsonAsync("/api/bookings", new
        {
            resourceId = $"Room-{Guid.NewGuid():N}",
            customer = new { name = "Ana", email = "ana@example.com" },
            start,
            end = start.AddHours(1),
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private Task<HttpResponseMessage> CancelAsync(Guid id, object? body = null) =>
        Client().PostAsJsonAsync($"/api/bookings/{id}/cancel", body, CancellationToken.None);

    private async Task<string> StatusOfAsync(Guid id)
    {
        using var body = JsonDocument.Parse(await Client().GetStringAsync($"/api/bookings/{id}"));
        return body.RootElement.GetProperty("status").GetString()!;
    }

    private static async Task<string?> CodeOfAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("code").GetString();
    }

    [DockerFact]
    public async Task Cancel_ConReservaPendienteYMotivo_Devuelve200YQuedaCancelled()
    {
        var id = await CreateAsync();

        var response = await CancelAsync(id, new { reason = "Cambio de planes" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", body.RootElement.GetProperty("status").GetString());
        Assert.Equal("Cancelled", await StatusOfAsync(id));
    }

    [DockerFact]
    public async Task Cancel_SinCuerpo_Devuelve200()
    {
        var id = await CreateAsync();

        var response = await Client().PostAsync($"/api/bookings/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cancelled", await StatusOfAsync(id));
    }

    [DockerFact]
    public async Task Cancel_ConReservaConfirmada_Devuelve200()
    {
        var id = await CreateAsync();
        await Client().PostAsync($"/api/bookings/{id}/confirm", null);

        var response = await CancelAsync(id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cancelled", await StatusOfAsync(id));
    }

    [DockerFact]
    public async Task Cancel_ConReservaYaCancelada_Devuelve422ConCodigo()
    {
        var id = await CreateAsync();
        await CancelAsync(id);

        var response = await CancelAsync(id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("booking.invalid_transition", await CodeOfAsync(response));
    }

    [DockerFact]
    public async Task Cancel_ConReservaInexistente_Devuelve404()
    {
        var response = await CancelAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("booking.not_found", await CodeOfAsync(response));
    }

    [DockerFact]
    public async Task Cancel_ConMotivoDemasiadoLargo_Devuelve400YNoCancela()
    {
        var id = await CreateAsync();

        var response = await CancelAsync(id, new { reason = new string('x', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Pending", await StatusOfAsync(id));
    }
}
