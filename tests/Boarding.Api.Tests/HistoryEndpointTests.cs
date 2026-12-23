using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Boarding.Api.Tests;

// Runs the real API in memory and talks to it over HTTP, so these tests check what a client sees.
public sealed class HistoryEndpointTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 4, 12, 6, 0, 0, TimeSpan.Zero);

    // Each test gets its own database file, so tests never see each other's taps.
    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-test-{Guid.NewGuid():N}.db");
    private readonly FakeTimeProvider clock = new(Start);
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public HistoryEndpointTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => {
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}");
            host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock));
        });
        client = factory.CreateClient();
    }

    [Fact]
    public async Task OldRequestStillReturnsThePlainArrayOfEveryAttempt()
    {
        // A client written before pagination: no query parameters, expects a JSON array.
        await TapThreeTimes();

        var response = await client.GetAsync("/api/v1/validations/J-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("X-Next-Before"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, body.RootElement.ValueKind);
        Assert.Equal(["3", "2", "1"], VehicleCodes(body));
        var first = body.RootElement[0];
        Assert.Equal(["vehicleCode", "atUtc", "allowed", "reason"], first.EnumerateObject().Select(property => property.Name));
        Assert.Equal("2026-04-12T06:02:00Z", first.GetProperty("atUtc").GetString());
    }

    [Fact]
    public async Task NewRequestReturnsOnePageAndTheCursorToTheNextOne()
    {
        // A client that uses pagination: asks for 2, then follows the X-Next-Before header.
        await TapThreeTimes();

        var firstPage = await client.GetAsync("/api/v1/validations/J-01?limit=2");
        using var firstBody = JsonDocument.Parse(await firstPage.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, firstPage.StatusCode);
        Assert.Equal(["3", "2"], VehicleCodes(firstBody));
        var cursor = Assert.Single(firstPage.Headers.GetValues("X-Next-Before"));

        var secondPage = await client.GetAsync($"/api/v1/validations/J-01?limit=2&before={cursor}");
        using var secondBody = JsonDocument.Parse(await secondPage.Content.ReadAsStringAsync());
        Assert.Equal(["1"], VehicleCodes(secondBody));
        Assert.False(secondPage.Headers.Contains("X-Next-Before"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(201)]
    public async Task LimitOutsideOneTo200IsABadRequest(int limit)
    {
        var response = await client.GetAsync($"/api/v1/validations/J-01?limit={limit}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SupportPageOriginMayReadHistoryAndTheCursorHeader()
    {
        // The support page runs on its own dev server (Vite, port 5173), so the browser sends an Origin
        // and only lets the page read the response, and the X-Next-Before header, if the API allows it.
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/validations/J-01?limit=2");
        request.Headers.Add("Origin", "http://localhost:5173");

        var response = await client.SendAsync(request);

        Assert.Equal("http://localhost:5173", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("X-Next-Before", response.Headers.GetValues("Access-Control-Expose-Headers"));
    }

    [Fact]
    public async Task OtherOriginsAreNotAllowed()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/validations/J-01");
        request.Headers.Add("Origin", "https://example.com");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // J-01 on buses 1, 2 and 3, one minute apart (06:00, 06:01, 06:02).
    private async Task TapThreeTimes()
    {
        foreach (var vehicle in new[] { "1", "2", "3" }) {
            var response = await client.PostAsJsonAsync("/api/v1/validations",
                new { ticketCode = "J-01", vehicleCode = vehicle });
            response.EnsureSuccessStatusCode();
            clock.Advance(TimeSpan.FromMinutes(1));
        }
    }

    private static IEnumerable<string?> VehicleCodes(JsonDocument body) =>
        body.RootElement.EnumerateArray().Select(attempt => attempt.GetProperty("vehicleCode").GetString()).ToList();

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
    }
}
