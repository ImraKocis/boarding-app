using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Application.Validations.Rules;
using Boarding.Core.Validations;
using Boarding.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Boarding.Application.Tests;

public sealed class ValidateTicketTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 4, 12, 6, 0, 0, TimeSpan.Zero);

    private static readonly OperatorCalendar ZagrebCalendar = new(TimeZoneInfo.FindSystemTimeZoneById("Europe/Zagreb"));

    private static readonly ITicketRule[] Rules = [new SingleUseRule(), new TimedRule(), new MonthlyRule(ZagrebCalendar)];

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
        var j01 = (await history.Handle(new("J-01"), default)).Items;
        var x99 = (await history.Handle(new("X-99"), default)).Items;

        Assert.Equal(2, j01.Count);
        Assert.Contains(j01, attempt => attempt.Allowed);
        Assert.Contains(j01, attempt => !attempt.Allowed && attempt.Reason == "used");

        var unknown = Assert.Single(x99);
        Assert.False(unknown.Allowed);
        Assert.Equal("unknown", unknown.Reason);
    }

    [Fact]
    public async Task HistoryExplainsARetryAfterALostReply()
    {
        // The passenger complaint: the first tap was allowed, but the reply never reached the reader.
        // The service cannot know that, so the retry is declined; support sees both taps and can explain.
        await Validate("J-01", "17");
        clock.Advance(TimeSpan.FromSeconds(5));
        var retry = await Validate("J-01", "17");

        var items = (await new GetHistoryQueryHandler(context).Handle(new("J-01"), default)).Items;

        Assert.False(retry.Allowed);
        Assert.Equal("used", retry.Reason);
        Assert.Equal(
            [
                new("17", Start.AddSeconds(5).UtcDateTime, false, "used"),
                new("17", Start.UtcDateTime, true, null)
            ],
            items);
    }

    [Fact]
    public async Task HistoryFindsTicketAfterManyOtherTaps()
    {
        await Validate("J-01");
        foreach (var number in Enumerable.Range(2, 25)) {
            await Validate($"J-{number:00}");
        }

        var page = await new GetHistoryQueryHandler(context).Handle(new("J-01"), default);

        Assert.Single(page.Items);
        Assert.Null(page.NextBefore);
    }

    [Fact]
    public async Task AttemptTimeComesFromTheClockAsUtc()
    {
        clock.Advance(TimeSpan.FromMinutes(5));
        await Validate("J-01");

        var item = Assert.Single((await new GetHistoryQueryHandler(context).Handle(new("J-01"), default)).Items);

        Assert.Equal(Start.AddMinutes(5).UtcDateTime, item.AtUtc);
        Assert.Equal(DateTimeKind.Utc, item.AtUtc.Kind);
    }

    [Fact]
    public async Task HistoryShowsNewestFirstWhenTimesAreEqual()
    {
        // The clock stands still, so both taps get the same AtUtc.
        await Validate("J-01");
        await Validate("J-01");

        var items = (await new GetHistoryQueryHandler(context).Handle(new("J-01"), default)).Items;

        Assert.Collection(items,
            newest => Assert.Equal("used", newest.Reason),
            oldest => Assert.True(oldest.Allowed));
    }

    [Fact]
    public async Task LimitReturnsTheNewestAttemptsAndACursor()
    {
        foreach (var vehicle in new[] { "1", "2", "3" }) {
            await Validate("J-01", vehicle);
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        var page = await new GetHistoryQueryHandler(context).Handle(new("J-01", Limit: 2), default);

        Assert.Equal(["3", "2"], page.Items.Select(item => item.VehicleCode));
        Assert.NotNull(page.NextBefore);
    }

    [Fact]
    public async Task FollowingTheCursorVisitsEveryAttemptOnceEvenWhenTimesAreEqual()
    {
        // The clock stands still: all four taps share one AtUtc, so only Id can split the pages.
        foreach (var vehicle in new[] { "1", "2", "3", "4" }) {
            await Validate("J-01", vehicle);
        }
        var history = new GetHistoryQueryHandler(context);

        var first = await history.Handle(new("J-01", Limit: 2), default);
        var second = await history.Handle(new("J-01", Limit: 2, Before: first.NextBefore), default);

        Assert.Equal(["4", "3"], first.Items.Select(item => item.VehicleCode));
        Assert.Equal(["2", "1"], second.Items.Select(item => item.VehicleCode));
        // Exactly four attempts fit in two pages, so there must be no cursor to an empty third page.
        Assert.Null(second.NextBefore);
    }

    [Fact]
    public void HistoryLookupHasAMatchingIndex()
    {
        // History filters by TicketCode and sorts by AtUtc, then Id: one index in that order serves both.
        var attempt = context.Model.FindEntityType(typeof(Attempt))!;

        Assert.Contains(attempt.GetIndexes(), index =>
            index.Properties.Select(property => property.Name).SequenceEqual(["TicketCode", "AtUtc", "Id"]));
    }

    [Fact]
    public async Task TimedTicketAllowsTransfersWithin90Minutes()
    {
        await Validate("V-01");
        clock.Advance(TimeSpan.FromMinutes(30));

        var transfer = await Validate("V-01", "32");

        Assert.True(transfer.Allowed);
        Assert.Null(transfer.Reason);
    }

    [Fact]
    public async Task TimedTicketIsDeclinedLongAfter90Minutes()
    {
        await Validate("V-01");
        clock.Advance(TimeSpan.FromHours(2));

        var late = await Validate("V-01");

        Assert.False(late.Allowed);
        Assert.Equal("expired", late.Reason);
    }

    [Fact]
    public async Task TimedTicketExpiresExactlyAt90Minutes()
    {
        await Validate("V-01");

        clock.Advance(TimeSpan.FromMinutes(90) - TimeSpan.FromSeconds(1));
        var lastSecond = await Validate("V-01");
        clock.Advance(TimeSpan.FromSeconds(1));
        var atNinetyMinutes = await Validate("V-01");

        Assert.True(lastSecond.Allowed);
        Assert.False(atNinetyMinutes.Allowed);
        Assert.Equal("expired", atNinetyMinutes.Reason);
    }

    [Theory]
    // Zagreb moves the clock back on 25 October 2026 and forward on 28 March 2027, both at 01:00 UTC.
    // (March 2027, not 2026: the test clock starts in April 2026 and cannot go back in time.)
    // A first tap at 00:30 UTC falls just before the change, so local-time maths would give the
    // passenger 150 (October) or 30 (March) real minutes instead of 90.
    [InlineData("2026-10-25T00:30:00Z")]
    [InlineData("2027-03-28T00:30:00Z")]
    public async Task TimedTicketLasts90RealMinutesAcrossTheClockChange(string firstTapUtc)
    {
        clock.SetUtcNow(DateTimeOffset.Parse(firstTapUtc).ToUniversalTime());
        await Validate("V-01");

        clock.Advance(TimeSpan.FromMinutes(89));
        var beforeExpiry = await Validate("V-01");
        clock.Advance(TimeSpan.FromMinutes(1));
        var atExpiry = await Validate("V-01");

        Assert.True(beforeExpiry.Allowed);
        Assert.False(atExpiry.Allowed);
        Assert.Equal("expired", atExpiry.Reason);
    }

    [Fact]
    public async Task MonthlyPassAllowsEveryTapInItsMonth()
    {
        // The clock starts on 12 April 2026, and M-04 is the April 2026 pass.
        var first = await Validate("M-04");
        clock.Advance(TimeSpan.FromHours(10));
        var second = await Validate("M-04");

        Assert.True(first.Allowed);
        Assert.True(second.Allowed);
    }

    [Fact]
    public async Task MonthlyPassIsDeclinedBeforeItsMonth()
    {
        // M-12 is the December 2026 pass; the clock is in April.
        var early = await Validate("M-12");

        Assert.False(early.Allowed);
        Assert.Equal("not_yet_valid", early.Reason);
    }

    [Fact]
    public async Task MonthlyPassIsDeclinedAfterItsMonth()
    {
        clock.SetUtcNow(new DateTimeOffset(2026, 5, 10, 6, 0, 0, TimeSpan.Zero));

        var late = await Validate("M-04");

        Assert.False(late.Allowed);
        Assert.Equal("expired", late.Reason);
    }

    [Fact]
    public async Task MonthlyPassStartsAtMidnightZagrebTime()
    {
        // 23:30 UTC on 30 November is 00:30 on 1 December in Zagreb, so the December pass is valid.
        clock.SetUtcNow(new DateTimeOffset(2026, 11, 30, 23, 30, 0, TimeSpan.Zero));

        var firstMinutes = await Validate("M-12");

        Assert.True(firstMinutes.Allowed);
    }

    [Fact]
    public async Task MonthlyPassEndsAtMidnightZagrebTime()
    {
        // 23:30 UTC on 31 December is 00:30 on 1 January in Zagreb, so the December pass has run out.
        clock.SetUtcNow(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero));

        var afterMidnight = await Validate("M-12");

        Assert.False(afterMidnight.Allowed);
        Assert.Equal("expired", afterMidnight.Reason);
    }

    private Task<Decision> Validate(string code, string vehicle = "17") =>
        new ValidateTicketCommandHandler(context, clock, Rules).Handle(new(code, vehicle), default);

    public async Task DisposeAsync()
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
