using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Boarding.Api.Tests;

// What the API does with ticket codes that are too long to be real.
public sealed class TicketCodeInputTests : IDisposable
{
    private static readonly string LongestAllowedCode = "J-" + new string('1', 10); // 12 characters
    private static readonly string TooLongCode = LongestAllowedCode + "1"; // 13 characters

    // Each test gets its own database file, so tests never see each other's taps.
    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public TicketCodeInputTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}"));
        client = factory.CreateClient();
    }

    [Fact]
    public async Task TapWithATicketCodeOver12CharactersIsABadRequest()
    {
        // Without a limit, anyone could fill the database with megabyte-long "codes".
        var response = await Tap(TooLongCode);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task HistoryForATicketCodeOver12CharactersIsABadRequest()
    {
        var response = await client.GetAsync($"/api/v1/validations/{TooLongCode}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TicketCodeOf12CharactersIsStillDecided()
    {
        // The limit only stops oversized input; an unknown code of allowed length is still recorded.
        var response = await Tap(LongestAllowedCode);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("unknown", body.RootElement.GetProperty("reason").GetString());
    }

    private Task<HttpResponseMessage> Tap(string ticketCode) =>
        client.PostAsJsonAsync("/api/v1/validations", new { ticketCode, vehicleCode = "17" });

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
    }
}
