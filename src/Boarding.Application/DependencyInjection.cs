using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Application.Validations.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace Boarding.Application;

public static class DependencyInjection
{
    // The command and query handlers the API calls, and one rule per ticket kind (stateless).
    // Calendar rules use the operator's time zone, which the host passes in.
    public static IServiceCollection AddApplication(this IServiceCollection services, TimeZoneInfo operatorTimeZone) =>
        services
            .AddSingleton(new OperatorCalendar(operatorTimeZone))
            .AddSingleton<ITicketRule, SingleUseRule>()
            .AddSingleton<ITicketRule, TimedRule>()
            .AddSingleton<ITicketRule, MonthlyRule>()
            .AddScoped<ValidateTicketCommandHandler>()
            .AddScoped<GetHistoryQueryHandler>();
}
