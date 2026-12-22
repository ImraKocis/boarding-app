using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Xunit;

namespace Boarding.Api.Tests;

// What the API does with ticket codes that are too long to be real, and the trace a rejection leaves.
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
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => {
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}");
            // Keeps every log line in memory, so a test can read what the service wrote.
            host.ConfigureLogging(logging => logging.AddFakeLogging());
        });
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

    [Fact]
    public async Task RejectedTapIsLoggedWithItsTraceIdButNotTheCode()
    {
        var response = await Tap(TooLongCode);

        var warning = Assert.Single(Warnings());
        Assert.Contains(await TraceIdIn(response), warning);
        Assert.Contains("ticketCode", warning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(TooLongCode, warning);
    }

    [Fact]
    public async Task RejectedHistoryLookupIsLoggedWithoutTheCodeFromTheAddress()
    {
        // The code is part of the address here, so the log names the route, not the requested path.
        var response = await client.GetAsync($"/api/v1/validations/{TooLongCode}");

        var warning = Assert.Single(Warnings());
        Assert.Contains(await TraceIdIn(response), warning);
        Assert.DoesNotContain(TooLongCode, warning);
    }

    private Task<HttpResponseMessage> Tap(string ticketCode) =>
        client.PostAsJsonAsync("/api/v1/validations", new { ticketCode, vehicleCode = "17" });

    // The ID the client gets in the 400 reply: support can look up the log line with it.
    private static async Task<string> TraceIdIn(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.GetProperty("traceId").GetString()!;
    }

    private IEnumerable<string> Warnings() =>
        factory.Services.GetFakeLogCollector().GetSnapshot()
            .Where(record => record.Level == LogLevel.Warning)
            .Select(record => record.Message)
            .ToList();

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
    }
}
