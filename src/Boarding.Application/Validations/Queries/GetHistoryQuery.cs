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
        if (query.Limit is { } requested) {
            ArgumentOutOfRangeException.ThrowIfLessThan(requested, 1, nameof(query.Limit));
        }

        // Moved the ticket filter to run in the database, every attempt for this ticket is returned.
        var attempts = context.Attempts.AsNoTracking().Where(attempt => attempt.TicketCode == query.TicketCode);

        if (query.Before is { } before) {
            // Keyset paging: continue right after the cursor attempt in (AtUtc, Id) order. Unlike skipping
            // N rows, new taps arriving at the top cannot shift or repeat what the next page returns.
            var cursor = await attempts.Where(attempt => attempt.Id == before)
                .Select(attempt => new { attempt.AtUtc, attempt.Id })
                .FirstOrDefaultAsync(cancellationToken);
            // A cursor that is not an attempt of this ticket points nowhere: there is nothing before it.
            if (cursor is null) {
                return new HistoryPage([], null);
            }
            attempts = attempts.Where(attempt => attempt.AtUtc < cursor.AtUtc
                || (attempt.AtUtc == cursor.AtUtc && attempt.Id < cursor.Id));
        }

        // Attempts can share the same AtUtc (e.g. a clock that stands still), and SQL gives no order for
        // ties. Id grows with every insert, so it keeps the later attempt first.
        var ordered = attempts.OrderByDescending(attempt => attempt.AtUtc).ThenByDescending(attempt => attempt.Id);
        // Read one row more than asked: if it exists, there is a next page.
        var rows = await (query.Limit is { } limit ? ordered.Take(limit + 1) : ordered)
            .ToListAsync(cancellationToken);

        long? nextBefore = null;
        if (query.Limit is { } pageSize && rows.Count > pageSize) {
            rows.RemoveAt(pageSize);
            nextBefore = rows[^1].Id;
        }

        // SQLite returns DateTime without a kind; SpecifyKind(Utc) keeps the "Z" in the JSON (2026-04-12T06:00:00Z).
        var items = rows
            .Select(attempt => new HistoryItem(attempt.VehicleCode, DateTime.SpecifyKind(attempt.AtUtc, DateTimeKind.Utc),
                attempt.Allowed, attempt.Reason)).ToList();
        return new HistoryPage(items, nextBefore);
    }
}
