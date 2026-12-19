using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Boarding.Application;

public static class DependencyInjection
{
    // The command and query handlers the API calls.
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<ValidateTicketCommandHandler>()
            .AddScoped<GetHistoryQueryHandler>();
}
