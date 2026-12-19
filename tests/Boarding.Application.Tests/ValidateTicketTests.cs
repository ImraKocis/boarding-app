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

    // TODO F9: passes thanks to the FIRST tap only - the declined second tap is never checked (hides F1).
    [Fact]
    public async Task HistoryIsAvailableAfterSecondBoarding()
    {
        await Validate("J-01");
        await Validate("J-01");
        var items = await new GetHistoryQueryHandler(context).Handle(new("J-01"), default);
        Assert.Contains(items, item => item.VehicleCode == "17");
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
