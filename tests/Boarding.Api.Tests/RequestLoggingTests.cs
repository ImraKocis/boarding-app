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

// Every request leaves one log line with its status code, and the trace ID a client gets in an error reply
// leads to that line.
public sealed class RequestLoggingTests : IDisposable
{
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";

    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public RequestLoggingTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => {
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}");
            // Keeps every log line in memory, so a test can read what the service wrote.
            host.ConfigureLogging(logging => logging.AddFakeLogging());
        });
        client = factory.CreateClient();
    }

    [Fact]
    public async Task EveryRequestIsLoggedWithItsStatusCode()
    {
        await client.PostAsJsonAsync("/api/v1/validations", new { ticketCode = "J-01", vehicleCode = "17" });

        var line = Assert.Single(RequestLogLines());
        Assert.Contains("POST", line.Message);
        Assert.Contains("/api/v1/validations", line.Message);
        Assert.Contains("StatusCode: 200", line.Message);
    }

    [Fact]
    public async Task RejectedRequestIsLoggedWithTheTraceIdFromItsReply()
    {
        var response = await client.PostAsJsonAsync("/api/v1/validations",
            new { ticketCode = "J-12345678901", vehicleCode = "17" });

        var line = Assert.Single(RequestLogLines());
        Assert.Contains("StatusCode: 400", line.Message);
        Assert.Equal(await TraceIdIn(response), TraceIdOf(line));
    }

    private IReadOnlyList<FakeLogRecord> RequestLogLines() =>
        factory.Services.GetFakeLogCollector().GetSnapshot()
            .Where(record => record.Category == RequestLogCategory)
            .ToList();

    // The reply's traceId has the form 00-<trace id>-<span id>-00; the log line carries the trace id part.
    private static async Task<string> TraceIdIn(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.GetProperty("traceId").GetString()!.Split('-')[1];
    }

    private static string? TraceIdOf(FakeLogRecord line) =>
        line.Scopes
            .OfType<IEnumerable<KeyValuePair<string, object?>>>()
            .SelectMany(scope => scope)
            .FirstOrDefault(entry => entry.Key == "TraceId").Value?.ToString();

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
    }
}
