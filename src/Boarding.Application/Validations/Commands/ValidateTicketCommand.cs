using Boarding.Application.Interfaces;
using Boarding.Application.Validations.Rules;
using Boarding.Core.Tickets;
using Boarding.Core.Validations;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Commands;

public sealed record ValidateTicketCommand(string TicketCode, string VehicleCode);
public sealed record Decision(bool Allowed, string? Reason)
{
    public static readonly Decision Allow = new(true, null);
    public static Decision Declined(string reason) => new(false, reason);
}

public sealed class ValidateTicketCommandHandler(IBoardingDbContext context, TimeProvider clock,
    IEnumerable<ITicketRule> rules)
{
    private readonly Dictionary<TicketKind, ITicketRule> rulesByKind = rules.ToDictionary(rule => rule.Kind);

    public async Task<Decision> Handle(ValidateTicketCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        try {
            return await DecideAndRecord(command, now, cancellationToken);
        }
        catch (DbUpdateConcurrencyException) {
            // Another reader started this ticket between our read and our save (two taps at once).
            // Forget what we read and decide again on what it saved. The ticket is started now and
            // no rule changes a started ticket, so the second save cannot conflict.
            context.ChangeTracker.Clear();
            return await DecideAndRecord(command, now, cancellationToken);
        }
    }

    private async Task<Decision> DecideAndRecord(ValidateTicketCommand command, DateTime now,
        CancellationToken cancellationToken)
    {
        // TODO F15: codes are matched exactly ("j-01", "J-01 " are unknown) - decide and document.
        var ticket = await context.Tickets.SingleOrDefaultAsync(x => x.Code == command.TicketCode, cancellationToken);
        if (ticket is null) { return await Record(command, now, Decision.Declined("unknown"), cancellationToken); }

        // TODO F7: a retry after a lost response is declined as "used" (the passenger complaint).
        var decision = rulesByKind[ticket.Kind].Decide(ticket, now);
        return await Record(command, now, decision, cancellationToken);
    }

    // Every decision, allowed or declined, is saved so support can see the full history.
    private async Task<Decision> Record(ValidateTicketCommand command, DateTime now, Decision decision,
        CancellationToken cancellationToken)
    {
        context.Attempts.Add(new Attempt {
            TicketCode = command.TicketCode,
            VehicleCode = command.VehicleCode,
            AtUtc = now,
            Allowed = decision.Allowed,
            Reason = decision.Reason
        });
        await context.SaveChangesAsync(cancellationToken);
        return decision;
    }
}
