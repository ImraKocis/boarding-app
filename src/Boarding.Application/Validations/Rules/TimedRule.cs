using Boarding.Application.Validations.Commands;
using Boarding.Core.Tickets;

namespace Boarding.Application.Validations.Rules;

// Unlimited transfers until 90 minutes after the first allowed tap.
public sealed class TimedRule : ITicketRule
{
    private static readonly TimeSpan Validity = TimeSpan.FromMinutes(90);

    public TicketKind Kind => TicketKind.Timed;

    public Decision Decide(Ticket ticket, DateTime nowUtc)
    {
        if (ticket.FirstUseUtc is not { } firstUse) {
            ticket.FirstUseUtc = nowUtc;
            return Decision.Allow;
        }

        // TODO F6: confirm the exact edge (a tap at 90:00) and the daylight-saving change with tests.
        return nowUtc < firstUse + Validity ? Decision.Allow : Decision.Declined("expired");
    }
}
