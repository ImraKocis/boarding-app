using Boarding.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Queries;

public sealed record GetHistoryQuery(string TicketCode);
public sealed record HistoryItem(string VehicleCode, DateTime AtUtc, bool Allowed, string? Reason);

public sealed class GetHistoryQueryHandler(IBoardingDbContext context)
{
    public async Task<IReadOnlyList<HistoryItem>> Handle(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        // Moved the ticket filter to run in the database, every attempt for this ticket is returned.
        // Attempts can share the same AtUtc (e.g. a clock that stands still), and SQL gives no order for
        // ties. Id grows with every insert, so it keeps the later attempt first.
        var attempts = await context.Attempts.AsNoTracking()
            .Where(x => x.TicketCode == query.TicketCode)
            .OrderByDescending(x => x.AtUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        // TODO F13: keep SpecifyKind(Utc) - SQLite returns DateTime without a kind, JSON would lose the "Z".
        return attempts
            .Select(x => new HistoryItem(x.VehicleCode, DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc),
                x.Allowed, x.Reason)).ToList();
    }
}
