using Boarding.Application.Interfaces;
using Boarding.Core.Tickets;
using Boarding.Core.Validations;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Infrastructure.Persistence;

public sealed class BoardingDbContext(DbContextOptions<BoardingDbContext> options) : DbContext(options), IBoardingDbContext
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Attempt> Attempts => Set<Attempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>().HasKey(ticket => ticket.Code);
        // A save that starts a ticket only succeeds if FirstUseUtc is still what we read
        // (UPDATE ... WHERE FirstUseUtc IS NULL), so two readers tapping at once cannot both start it.
        modelBuilder.Entity<Ticket>().Property(ticket => ticket.FirstUseUtc).IsConcurrencyToken();
        // History filters by TicketCode and sorts (and pages) by AtUtc, then Id - this index serves all three.
        modelBuilder.Entity<Attempt>().HasIndex(attempt => new { attempt.TicketCode, attempt.AtUtc, attempt.Id });
    }
}
