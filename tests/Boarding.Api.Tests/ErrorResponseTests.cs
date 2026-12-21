using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Boarding.Api.Tests;

// What a client sees when the service itself fails, here because the demo clock file is unreadable.
public sealed class ErrorResponseTests : IDisposable
{
    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-test-{Guid.NewGuid():N}.db");
    private readonly string clockFile = Path.Combine(Path.GetTempPath(), $"boarding-clock-{Guid.NewGuid():N}.txt");
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public ErrorResponseTests()
    {
        File.WriteAllText(clockFile, "not a time");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => {
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}");
            host.UseSetting("Demo:ClockFile", clockFile);
        });
        client = factory.CreateClient();
    }

    [Fact]
    public async Task FailureReturnsAProblemWithoutInternalDetails()
    {
        var response = await Tap();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal(500, problem.RootElement.GetProperty("status").GetInt32());
        // The cause belongs in the log, not in the reply.
        Assert.DoesNotContain("FormatException", body);
        Assert.DoesNotContain("not a time", body);
    }

    [Fact]
    public async Task FailedTapDoesNotUseUpTheTicket()
    {
        await Tap();
        File.WriteAllText(clockFile, "2026-04-12T06:00:00Z");

        var retry = await Tap();

        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        using var decision = JsonDocument.Parse(await retry.Content.ReadAsStringAsync());
        Assert.True(decision.RootElement.GetProperty("allowed").GetBoolean());
    }

    private Task<HttpResponseMessage> Tap() =>
        client.PostAsJsonAsync("/api/v1/validations", new { ticketCode = "J-01", vehicleCode = "17" });

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
        File.Delete(clockFile);
    }
}
