using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookings.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class ConfirmBookingTests(ApiFixture fixture)
{
    private static readonly DateTimeOffset Base = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(60), TimeSpan.Zero);

    private HttpClient Client() => fixture.Factory!.CreateClient();

    private static string NewResource() => $"Room-{Guid.NewGuid():N}";

    private async Task<Guid> CreateAsync(string resourceId, double startHour, double endHour)
    {
        var response = await Client().PostAsJsonAsync("/api/bookings", new
        {
            resourceId,
            customer = new { name = "Ana", email = "ana@example.com" },
            start = Base.AddHours(startHour),
            end = Base.AddHours(endHour),
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private Task<HttpResponseMessage> ConfirmAsync(Guid id) => Client().PostAsync($"/api/bookings/{id}/confirm", null);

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
    public async Task Confirm_ConReservaPendienteSinSolape_Devuelve200YQuedaConfirmed()
    {
        var id = await CreateAsync(NewResource(), 10, 11);

        var response = await ConfirmAsync(id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(id, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal("Confirmed", body.RootElement.GetProperty("status").GetString());
        Assert.Equal("Confirmed", await StatusOfAsync(id));
    }

    [DockerFact]
    public async Task Confirm_ConSolapeConOtraConfirmada_Devuelve409YNoCambiaElEstado()
    {
        var resource = NewResource();
        var first = await CreateAsync(resource, 10, 11);
        var second = await CreateAsync(resource, 10.5, 11.5);
        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(first)).StatusCode);

        var response = await ConfirmAsync(second);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("booking.overlap", await CodeOfAsync(response));
        Assert.Equal("Pending", await StatusOfAsync(second));
    }

    [DockerFact]
    public async Task Confirm_ConReservaAdyacenteConfirmada_Devuelve200()
    {
        var resource = NewResource();
        var first = await CreateAsync(resource, 10, 11);
        var adjacent = await CreateAsync(resource, 11, 12);
        await ConfirmAsync(first);

        var response = await ConfirmAsync(adjacent);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [DockerFact]
    public async Task Confirm_ConSolapeEnOtroRecurso_Devuelve200()
    {
        var first = await CreateAsync(NewResource(), 10, 11);
        var other = await CreateAsync(NewResource(), 10, 11);
        await ConfirmAsync(first);

        var response = await ConfirmAsync(other);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [DockerFact]
    public async Task Confirm_ConReservaYaConfirmada_Devuelve422()
    {
        var id = await CreateAsync(NewResource(), 10, 11);
        await ConfirmAsync(id);

        var response = await ConfirmAsync(id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("booking.invalid_transition", await CodeOfAsync(response));
    }

    [DockerFact]
    public async Task Confirm_ConReservaCancelada_Devuelve422()
    {
        var id = await CreateAsync(NewResource(), 10, 11);
        await Client().PostAsync($"/api/bookings/{id}/cancel", null);

        var response = await ConfirmAsync(id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("booking.invalid_transition", await CodeOfAsync(response));
        Assert.Equal("Cancelled", await StatusOfAsync(id));
    }

    [DockerFact]
    public async Task Confirm_ConReservaInexistente_Devuelve404()
    {
        var response = await ConfirmAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("booking.not_found", await CodeOfAsync(response));
    }

    [DockerFact]
    public async Task Confirm_DosSolapadasEnParalelo_SoloUnaQuedaConfirmed()
    {
        var resource = NewResource();
        var ids = new[]
        {
            await CreateAsync(resource, 10, 12),
            await CreateAsync(resource, 11, 13),
            await CreateAsync(resource, 10.5, 11.5),
        };

        var responses = await Task.WhenAll(ids.Select(ConfirmAsync));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var statuses = await Task.WhenAll(ids.Select(StatusOfAsync));
        Assert.Equal(1, statuses.Count(s => s == "Confirmed"));
    }
}
