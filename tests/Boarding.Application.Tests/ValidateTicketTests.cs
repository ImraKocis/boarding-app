using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Boarding.Application.Tests;

public sealed class ValidateTicketTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 4, 12, 6, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection connection = new("Data Source=:memory:");
    // A clock the tests control: it stands still until a test moves it with clock.Advance(...).
    private readonly FakeTimeProvider clock = new(Start);
    private BoardingDbContext context = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        context = new(new DbContextOptionsBuilder<BoardingDbContext>().UseSqlite(connection).Options);
        await DemoData.InitializeAsync(context);
    }

    [Fact]
    public async Task FirstBoardingIsAllowed()
    {
        var result = await Validate("J-01");
        Assert.True(result.Allowed);
    }

    [Fact]
    public async Task SingleTicketCannotBeUsedTwice()
    {
        await Validate("J-01");
        var second = await Validate("J-01");
        Assert.False(second.Allowed);
        Assert.Equal("used", second.Reason);
    }

    [Fact]
    public async Task DeclinedAttemptsAreRecordedInHistory()
    {
        await Validate("J-01");
        await Validate("J-01");
        await Validate("X-99");

        var history = new GetHistoryQueryHandler(context);
        var j01 = await history.Handle(new("J-01"), default);
        var x99 = await history.Handle(new("X-99"), default);

        Assert.Equal(2, j01.Count);
        Assert.Contains(j01, a => a.Allowed);
        Assert.Contains(j01, a => !a.Allowed && a.Reason == "used");

        var unknown = Assert.Single(x99);
        Assert.False(unknown.Allowed);
        Assert.Equal("unknown", unknown.Reason);
    }

    [Fact]
    public async Task HistoryFindsTicketAfterManyOtherTaps()
    {
        await Validate("J-01");
        foreach (var number in Enumerable.Range(2, 25)) {
            await Validate($"J-{number:00}");
        }

        var items = await new GetHistoryQueryHandler(context).Handle(new("J-01"), default);

        Assert.Single(items);
    }

    [Fact]
    public async Task AttemptTimeComesFromTheClockAsUtc()
    {
        clock.Advance(TimeSpan.FromMinutes(5));
        await Validate("J-01");

        var item = Assert.Single(await new GetHistoryQueryHandler(context).Handle(new("J-01"), default));

        Assert.Equal(Start.AddMinutes(5).UtcDateTime, item.AtUtc);
        Assert.Equal(DateTimeKind.Utc, item.AtUtc.Kind);
    }

    [Fact]
    public async Task HistoryShowsNewestFirstWhenTimesAreEqual()
    {
        // The clock stands still, so both taps get the same AtUtc.
        await Validate("J-01");
        await Validate("J-01");

        var items = await new GetHistoryQueryHandler(context).Handle(new("J-01"), default);

        Assert.Collection(items,
            newest => Assert.Equal("used", newest.Reason),
            oldest => Assert.True(oldest.Allowed));
    }

    private Task<Decision> Validate(string code) =>
        new ValidateTicketCommandHandler(context, clock).Handle(new(code, "17"), default);

    public async Task DisposeAsync()
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
