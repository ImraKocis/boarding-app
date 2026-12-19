using Boarding.Application.Interfaces;
using Boarding.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Boarding.Infrastructure;

public static class DependencyInjection
{
    // The SQLite database, also offered to the handlers through IBoardingDbContext.
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<BoardingDbContext>(options => options.UseSqlite(connectionString))
            .AddScoped<IBoardingDbContext>(provider => provider.GetRequiredService<BoardingDbContext>());
}
