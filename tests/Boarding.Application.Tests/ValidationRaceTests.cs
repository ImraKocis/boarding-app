using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Rules;
using Boarding.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Boarding.Application.Tests;

// Two readers tap the same ticket at the same moment. Each request has its own DbContext and
// connection, as in the running API, so the database is the only thing they share.
public sealed class ValidationRaceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 4, 12, 6, 0, 0, TimeSpan.Zero);

    private static readonly OperatorCalendar ZagrebCalendar = new(TimeZoneInfo.FindSystemTimeZoneById("Europe/Zagreb"));

    private static readonly ITicketRule[] Rules = [new SingleUseRule(), new TimedRule(), new MonthlyRule(ZagrebCalendar)];

    // A file, not :memory:, because an in-memory database lives inside one connection.
    private readonly string databaseFile = Path.Combine(Path.GetTempPath(), $"boarding-race-{Guid.NewGuid():N}.db");
    private readonly FakeTimeProvider clock = new(Start);

    public async Task InitializeAsync()
    {
        await using var setupContext = CreateContext();
        await DemoData.InitializeAsync(setupContext);
    }

    [Fact]
    public async Task TwoReadersTappingOneSingleTicketAtOnceAllowOnlyOne()
    {
        // Holds every save until both requests have read the ticket: the unlucky timing, every run.
        var gate = new SaveGate(requests: 2);
        await using var firstReader = CreateContext(gate);
        await using var secondReader = CreateContext(gate);

        var decisions = await Task.WhenAll(
            Validate(firstReader, "J-05", vehicle: "17"),
            Validate(secondReader, "J-05", vehicle: "6"));

        Assert.Single(decisions, decision => decision.Allowed);
        Assert.Single(decisions, decision => !decision.Allowed && decision.Reason == "used");
    }

    private Task<Decision> Validate(BoardingDbContext context, string code, string vehicle) =>
        // Task.Run so each request runs on its own thread, like two HTTP requests would.
        Task.Run(() => new ValidateTicketCommandHandler(context, clock, Rules).Handle(new(code, vehicle), default));

    private BoardingDbContext CreateContext(SaveGate? gate = null)
    {
        var options = new DbContextOptionsBuilder<BoardingDbContext>().UseSqlite($"Data Source={databaseFile}");
        if (gate is not null) { options.AddInterceptors(gate); }
        return new BoardingDbContext(options.Options);
    }

    public Task DisposeAsync()
    {
        // Pooled connections keep the file open; release them so it can be deleted.
        SqliteConnection.ClearAllPools();
        File.Delete(databaseFile);
        return Task.CompletedTask;
    }

    // Lets no save through until the given number of requests are waiting to save.
    private sealed class SaveGate(int requests) : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrived;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref arrived) == requests) { allArrived.TrySetResult(); }
            await allArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            return result;
        }
    }
}
