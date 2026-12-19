using Boarding.Core.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Infrastructure.Persistence;

public static class DemoData
{
    public static async Task InitializeAsync(BoardingDbContext context)
    {
        // TODO F11: EnsureCreated does nothing if boarding.db already exists - an old file keeps the old schema.
        await context.Database.EnsureCreatedAsync();
        if (await context.Tickets.AnyAsync()) { return; }

        foreach (var number in Enumerable.Range(1, 40)) {
            context.Tickets.Add(new Ticket { Code = $"J-{number:00}", Kind = TicketKind.Single });
        }

        context.Tickets.AddRange(
            new Ticket { Code = "V-01", Kind = TicketKind.Timed },
            new Ticket { Code = "V-02", Kind = TicketKind.Timed },
            new Ticket { Code = "M-04", Kind = TicketKind.Monthly, Year = 2026, Month = 4 },
            new Ticket { Code = "M-12", Kind = TicketKind.Monthly, Year = 2026, Month = 12 });
        await context.SaveChangesAsync();
    }
}
