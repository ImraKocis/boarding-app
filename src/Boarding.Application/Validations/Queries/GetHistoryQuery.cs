using Boarding.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Validations.Queries;

public sealed record GetHistoryQuery(string TicketCode);
public sealed record HistoryItem(string VehicleCode, DateTime AtUtc, bool Allowed, string? Reason);

public sealed class GetHistoryQueryHandler(IBoardingDbContext context)
{
    public async Task<IReadOnlyList<HistoryItem>> Handle(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var recent = await context.Attempts.AsNoTracking().OrderByDescending(x => x.AtUtc)
            .Take(20).ToListAsync(cancellationToken);
        return recent.Where(x => x.TicketCode == query.TicketCode)
            .Select(x => new HistoryItem(x.VehicleCode, DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc),
                x.Allowed, x.Reason)).ToList();
    }
}
