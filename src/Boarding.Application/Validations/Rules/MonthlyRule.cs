using Boarding.Application.Validations.Commands;
using Boarding.Core.Tickets;

namespace Boarding.Application.Validations.Rules;

// Unlimited travel in the calendar month the pass was issued for.
public sealed class MonthlyRule : ITicketRule
{
    public TicketKind Kind => TicketKind.Monthly;

    public Decision Decide(Ticket ticket, DateTime nowUtc)
    {
        if (ticket is not { Year: { } year, Month: { } month }) { return Decision.Declined("unknown"); }

        // TODO F5: the month is taken from UTC, but the operator's calendar is Europe/Zagreb.
        var passMonth = year * 12 + month;
        var currentMonth = nowUtc.Year * 12 + nowUtc.Month;

        if (currentMonth < passMonth) { return Decision.Declined("not_yet_valid"); }
        return currentMonth > passMonth ? Decision.Declined("expired") : Decision.Allow;
    }
}
