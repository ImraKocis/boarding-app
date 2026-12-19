using Boarding.Api.Controllers;
using Boarding.Infrastructure.Persistence;

namespace Boarding.Api;

public static class ApiSetup
{
    // The system clock, or for demos the timestamp in the file named by Demo:ClockFile.
    public static IServiceCollection AddClock(this IServiceCollection services, IConfiguration configuration) =>
        services.AddSingleton<TimeProvider>(configuration["Demo:ClockFile"] is { Length: > 0 } path
            ? new DemoTimeProvider(path) : TimeProvider.System);

    // Only the support page may call the API from a browser; other web origins get no CORS approval.
    // The page reads the next-page cursor from a custom header, so that header must be exposed to it.
    public static IServiceCollection AddSupportPageCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("SupportPage:Origins").Get<string[]>() ?? [];
        return services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .WithMethods("GET")
            .WithExposedHeaders(HistoryPageExtensions.NextBeforeHeader)));
    }

    // Creates the database and the sample tickets on start.
    public static async Task InitializeDemoDataAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await DemoData.InitializeAsync(scope.ServiceProvider.GetRequiredService<BoardingDbContext>());
    }
}
