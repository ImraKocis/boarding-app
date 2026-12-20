using Boarding.Application.Validations.Commands;
using Boarding.Core.Tickets;

namespace Boarding.Application.Validations.Rules;

// Unlimited travel in the calendar month the pass was issued for. The month is the operator's
// local month, not the UTC one: at 23:30 UTC on 30 November it is already 1 December in Zagreb.
public sealed class MonthlyRule(OperatorCalendar calendar) : ITicketRule
{
    public TicketKind Kind => TicketKind.Monthly;

    public Decision Decide(Ticket ticket, DateTime nowUtc)
    {
        if (ticket is not { Year: { } year, Month: { } month }) { return Decision.Declined("unknown"); }

        var localNow = calendar.ToLocalTime(nowUtc);
        var passMonth = year * 12 + month;
        var currentMonth = localNow.Year * 12 + localNow.Month;

        if (currentMonth < passMonth) { return Decision.Declined("not_yet_valid"); }
        return currentMonth > passMonth ? Decision.Declined("expired") : Decision.Allow;
    }
}
