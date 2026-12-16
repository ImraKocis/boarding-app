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
        var ticket = await context.Tickets.SingleOrDefaultAsync(x => x.Code == command.TicketCode, cancellationToken);
        if (ticket is null) { return new(false, "unknown"); }
        if (ticket.FirstUseUtc.HasValue) { return new(false, "used"); }

        var now = clock.GetUtcNow().UtcDateTime;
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
