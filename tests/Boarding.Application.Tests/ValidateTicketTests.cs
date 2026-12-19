using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Boarding.Application.Tests;

public sealed class ValidateTicketTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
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

    // TODO F10: real clock - 90-minute expiry and month boundaries can't be tested; use FakeTimeProvider.
    private Task<Decision> Validate(string code) =>
        new ValidateTicketCommandHandler(context, TimeProvider.System).Handle(new(code, "17"), default);

    public async Task DisposeAsync()
    {
        await context.DisposeAsync();
        await connection.DisposeAsync();
    }
}
