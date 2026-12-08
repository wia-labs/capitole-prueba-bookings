using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookings.Api.IntegrationTests.Controllers;

[Collection(ApiCollection.Name)]
public class GetBookingsTests(ApiFixture fixture)
{
    private static readonly DateTimeOffset Base = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(30), TimeSpan.Zero);

    private HttpClient Client() => fixture.Factory!.CreateClient();

    private static string NewResource() => $"Room-{Guid.NewGuid():N}";

    private async Task<Guid> CreateAsync(string resourceId, int startHour, int endHour)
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

    private async Task<JsonDocument> GetAsync(string query)
    {
        var response = await Client().GetAsync($"/api/bookings?{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static string Iso(DateTimeOffset value) => Uri.EscapeDataString(value.ToString("O"));

    private static Guid[] Ids(JsonDocument body) =>
        body.RootElement.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToArray();

    [DockerFact]
    public async Task Get_FiltraPorRecurso_DevuelveSoloSusReservasConElFormatoDePaginacion()
    {
        var resource = NewResource();
        var mine = await CreateAsync(resource, 10, 11);
        await CreateAsync(NewResource(), 10, 11);

        using var body = await GetAsync($"resourceId={resource}");

        Assert.Equal([mine], Ids(body));
        Assert.Equal(1, body.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(20, body.RootElement.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("totalCount").GetInt32());
        var item = body.RootElement.GetProperty("items")[0];
        Assert.Equal(resource, item.GetProperty("resourceId").GetString());
        Assert.Equal("Pending", item.GetProperty("status").GetString());
        Assert.Equal("ana@example.com", item.GetProperty("customer").GetProperty("email").GetString());
    }

    [DockerFact]
    public async Task Get_ConRangoDeFechas_DevuelveSoloLasQueIntersectan()
    {
        var resource = NewResource();
        var before = await CreateAsync(resource, 8, 10);
        var overlapping = await CreateAsync(resource, 10, 12);
        var inside = await CreateAsync(resource, 12, 13);
        var after = await CreateAsync(resource, 14, 15);

        // El rango [10:30, 14:00) excluye la anterior y la posterior por adyacencia o distancia.
        using var body = await GetAsync($"resourceId={resource}&from={Iso(Base.AddHours(10.5))}&to={Iso(Base.AddHours(14))}");

        Assert.Equal([overlapping, inside], Ids(body));
        Assert.DoesNotContain(before, Ids(body));
        Assert.DoesNotContain(after, Ids(body));
    }

    [DockerFact]
    public async Task Get_ConRangoAdyacente_NoIncluyeLasReservasQueSoloTocanElExtremo()
    {
        var resource = NewResource();
        await CreateAsync(resource, 10, 11);

        using var body = await GetAsync($"resourceId={resource}&from={Iso(Base.AddHours(11))}&to={Iso(Base.AddHours(12))}");

        Assert.Empty(Ids(body));
        Assert.Equal(0, body.RootElement.GetProperty("totalCount").GetInt32());
    }

    [DockerFact]
    public async Task Get_ConFechasConOffset_ComparaEnUtc()
    {
        var resource = NewResource();
        var id = await CreateAsync(resource, 10, 11);
        var from = Base.AddHours(10).ToOffset(TimeSpan.FromHours(-3));

        using var body = await GetAsync($"resourceId={resource}&from={Iso(from)}");

        Assert.Equal([id], Ids(body));
    }

    [DockerFact]
    public async Task Get_Pagina_DevuelveElSubconjuntoYElTotal()
    {
        var resource = NewResource();
        var first = await CreateAsync(resource, 1, 2);
        var second = await CreateAsync(resource, 3, 4);
        var third = await CreateAsync(resource, 5, 6);

        using var page1 = await GetAsync($"resourceId={resource}&page=1&pageSize=2&sort=start");
        using var page2 = await GetAsync($"resourceId={resource}&page=2&pageSize=2&sort=start");
        using var page3 = await GetAsync($"resourceId={resource}&page=3&pageSize=2&sort=start");

        Assert.Equal([first, second], Ids(page1));
        Assert.Equal([third], Ids(page2));
        Assert.Empty(Ids(page3));
        Assert.Equal(3, page2.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page2.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(2, page2.RootElement.GetProperty("pageSize").GetInt32());
    }

    [DockerFact]
    public async Task Get_OrdenDescendente_InvierteElOrden()
    {
        var resource = NewResource();
        var first = await CreateAsync(resource, 1, 2);
        var second = await CreateAsync(resource, 3, 4);

        using var body = await GetAsync($"resourceId={resource}&sort=-start");

        Assert.Equal([second, first], Ids(body));
    }

    [DockerFact]
    public async Task Get_SinOrden_OrdenaPorInicioAscendente()
    {
        var resource = NewResource();
        var late = await CreateAsync(resource, 5, 6);
        var early = await CreateAsync(resource, 1, 2);

        using var body = await GetAsync($"resourceId={resource}");

        Assert.Equal([early, late], Ids(body));
    }

    [DockerFact]
    public async Task Get_SinCoincidencias_DevuelveListaVacia()
    {
        using var body = await GetAsync($"resourceId={NewResource()}");

        Assert.Empty(Ids(body));
        Assert.Equal(0, body.RootElement.GetProperty("totalCount").GetInt32());
    }

    [DockerTheory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("sort=nombre", "sort")]
    public async Task Get_ConParametrosInvalidos_Devuelve400ConErroresPorCampo(string query, string field)
    {
        var response = await Client().GetAsync($"/api/bookings?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ValidationFailure", body.RootElement.GetProperty("type").GetString());
        Assert.Contains(
            body.RootElement.GetProperty("errors").EnumerateArray(),
            e => e.GetProperty("propertyName").GetString() == field);
    }

    [DockerFact]
    public async Task Get_ConRangoInvertido_Devuelve400()
    {
        var response = await Client().GetAsync($"/api/bookings?from={Iso(Base.AddHours(5))}&to={Iso(Base.AddHours(4))}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [DockerFact]
    public async Task Get_ConFechaMalFormada_Devuelve400()
    {
        var response = await Client().GetAsync("/api/bookings?from=manana");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
