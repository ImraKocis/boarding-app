using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Boarding.Api.Tests;

// What a monitor or load balancer sees when it asks whether the service can reach its database.
public sealed class HealthEndpointTests : IDisposable
{
    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public HealthEndpointTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Boarding", $"Data Source={databaseFile}"));
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ReachableDatabaseReportsHealthy()
    {
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MissingDatabaseReportsUnhealthyWithoutTheCause()
    {
        // Creating the client started the service, which created the database; now it disappears.
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        // Only the verdict: which file is missing belongs to the operator, not to whoever asks.
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
    }
}
