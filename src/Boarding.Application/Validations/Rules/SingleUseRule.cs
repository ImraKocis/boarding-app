using Boarding.Application.Validations.Commands;
using Boarding.Core.Tickets;

namespace Boarding.Application.Validations.Rules;

// Valid for one boarding: after the first allowed tap it is used.
public sealed class SingleUseRule : ITicketRule
{
    public TicketKind Kind => TicketKind.Single;

    public Decision Decide(Ticket ticket, DateTime nowUtc)
    {
        if (ticket.FirstUseUtc.HasValue) { return Decision.Declined("used"); }

        ticket.FirstUseUtc = nowUtc;
        return Decision.Allow;
    }
}
