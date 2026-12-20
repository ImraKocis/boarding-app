using Boarding.Application.Validations.Commands;
using Boarding.Core.Tickets;

namespace Boarding.Application.Validations.Rules;

// One rule per ticket kind. A new kind adds a new rule class; the handler stays as it is.
public interface ITicketRule
{
    TicketKind Kind { get; }

    // Decides one tap. A rule that starts the ticket's validity sets FirstUseUtc on an allowed tap.
    Decision Decide(Ticket ticket, DateTime nowUtc);
}
