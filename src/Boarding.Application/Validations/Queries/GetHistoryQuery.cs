using Boarding.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Queries;

public sealed record GetHistoryQuery(string TicketCode);
public sealed record HistoryItem(string VehicleCode, DateTime AtUtc, bool Allowed, string? Reason);

public sealed class GetHistoryQueryHandler(IBoardingDbContext context)
{
    public async Task<IReadOnlyList<HistoryItem>> Handle(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        // TODO F2: Take(20) runs over ALL tickets in the database; the ticket filter below runs in memory.
        // TODO F8: equal AtUtc values (fixed demo clock) give an undefined order - add a tiebreak.
        var recent = await context.Attempts.AsNoTracking().OrderByDescending(x => x.AtUtc)
            .Take(20).ToListAsync(cancellationToken);
        // TODO F13: keep SpecifyKind(Utc) - SQLite returns DateTime without a kind, JSON would lose the "Z".
        return recent.Where(x => x.TicketCode == query.TicketCode)
            .Select(x => new HistoryItem(x.VehicleCode, DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc),
                x.Allowed, x.Reason)).ToList();
    }
}
