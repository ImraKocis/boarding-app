using Boarding.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Queries;

// Limit and Before are optional: without them the whole history comes back, as before.
public sealed record GetHistoryQuery(string TicketCode, int? Limit = null, long? Before = null);
public sealed record HistoryItem(string VehicleCode, DateTime AtUtc, bool Allowed, string? Reason);
// NextBefore is the cursor for the next (older) page; null when there is no next page.
public sealed record HistoryPage(IReadOnlyList<HistoryItem> Items, long? NextBefore);

public sealed class GetHistoryQueryHandler(IBoardingDbContext context)
{
    public async Task<HistoryPage> Handle(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        // TODO pagination: Limit and Before are not used yet - every attempt is returned.
        // Moved the ticket filter to run in the database, every attempt for this ticket is returned.
        // Attempts can share the same AtUtc (e.g. a clock that stands still), and SQL gives no order for
        // ties. Id grows with every insert, so it keeps the later attempt first.
        var attempts = await context.Attempts.AsNoTracking()
            .Where(x => x.TicketCode == query.TicketCode)
            .OrderByDescending(x => x.AtUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        // TODO F13: keep SpecifyKind(Utc) - SQLite returns DateTime without a kind, JSON would lose the "Z".
        var items = attempts
            .Select(x => new HistoryItem(x.VehicleCode, DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc),
                x.Allowed, x.Reason)).ToList();
        return new HistoryPage(items, null);
    }
}
