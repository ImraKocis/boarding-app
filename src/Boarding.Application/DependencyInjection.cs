using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Application.Validations.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace Boarding.Application;

public static class DependencyInjection
{
    // The command and query handlers the API calls, and one rule per ticket kind (stateless).
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton<ITicketRule, SingleUseRule>()
            .AddSingleton<ITicketRule, TimedRule>()
            .AddSingleton<ITicketRule, MonthlyRule>()
            .AddScoped<ValidateTicketCommandHandler>()
            .AddScoped<GetHistoryQueryHandler>();
}
