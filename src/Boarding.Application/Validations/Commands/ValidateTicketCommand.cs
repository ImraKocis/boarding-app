using Boarding.Application.Interfaces;
using Boarding.Core.Validations;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Commands;

public sealed record ValidateTicketCommand(string TicketCode, string VehicleCode);
public sealed record Decision(bool Allowed, string? Reason);

public sealed class ValidateTicketCommandHandler(IBoardingDbContext context, TimeProvider clock)
{
    public async Task<Decision> Handle(ValidateTicketCommand command, CancellationToken cancellationToken)
    {
        // TODO F15: codes are matched exactly ("j-01", "J-01 " are unknown) - decide and document.
        var ticket = await context.Tickets.SingleOrDefaultAsync(x => x.Code == command.TicketCode, cancellationToken);
        // TODO F1: declined attempts ("unknown", "used") return before any Attempt is saved.
        if (ticket is null) { return new(false, "unknown"); }
        // TODO F4: ticket.Kind is never read - timed tickets and monthly passes behave as single-use.
        // TODO F7: a retry after a lost response is declined as "used" (the passenger complaint).
        if (ticket.FirstUseUtc.HasValue) { return new(false, "used"); }

        var now = clock.GetUtcNow().UtcDateTime;
        // TODO F3: check-then-act race - two readers can both see FirstUseUtc == null and both allow.
        ticket.FirstUseUtc = now;
        context.Attempts.Add(new Attempt {
            TicketCode = command.TicketCode,
            VehicleCode = command.VehicleCode,
            AtUtc = now,
            Allowed = true
        });
        await context.SaveChangesAsync(cancellationToken);
        return new(true, null);
    }
}
