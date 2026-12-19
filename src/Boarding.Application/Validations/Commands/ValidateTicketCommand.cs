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
        var now = clock.GetUtcNow().UtcDateTime;
        // TODO F15: codes are matched exactly ("j-01", "J-01 " are unknown) - decide and document.
        var ticket = await context.Tickets.SingleOrDefaultAsync(x => x.Code == command.TicketCode, cancellationToken);
        if (ticket is null) { return await Record(command, now, false, "unknown", cancellationToken); }
        // TODO F4: ticket.Kind is never read - timed tickets and monthly passes behave as single-use.
        // TODO F7: a retry after a lost response is declined as "used" (the passenger complaint).
        if (ticket.FirstUseUtc.HasValue) { return await Record(command, now, false, "used", cancellationToken); }

        // TODO F3: check-then-act race - two readers can both see FirstUseUtc == null and both allow.
        ticket.FirstUseUtc = now;
        return await Record(command, now, true, null, cancellationToken);
    }

    // Every decision, allowed or declined, is saved so support can see the full history.
    private async Task<Decision> Record(ValidateTicketCommand command, DateTime now, bool allowed,
        string? reason, CancellationToken cancellationToken)
    {
        context.Attempts.Add(new Attempt {
            TicketCode = command.TicketCode,
            VehicleCode = command.VehicleCode,
            AtUtc = now,
            Allowed = allowed,
            Reason = reason
        });
        await context.SaveChangesAsync(cancellationToken);
        return new(allowed, reason);
    }
}
