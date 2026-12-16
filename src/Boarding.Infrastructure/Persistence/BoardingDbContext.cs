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
        modelBuilder.Entity<Ticket>().HasKey(x => x.Code);
        modelBuilder.Entity<Attempt>().HasIndex(x => x.AtUtc);
    }
}
