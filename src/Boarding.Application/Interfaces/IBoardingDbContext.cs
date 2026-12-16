using Boarding.Core.Tickets;
using Boarding.Core.Validations;
using Microsoft.EntityFrameworkCore;

namespace Boarding.Application.Interfaces;

public interface IBoardingDbContext
{
    DbSet<Ticket> Tickets { get; }
    DbSet<Attempt> Attempts { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
