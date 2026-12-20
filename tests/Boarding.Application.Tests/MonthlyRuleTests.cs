using Boarding.Application.Validations.Rules;
using Boarding.Core.Tickets;
using Xunit;

namespace Boarding.Application.Tests;

public sealed class MonthlyRuleTests
{
    private static readonly Ticket DecemberPass = new() { Code = "M-12", Kind = TicketKind.Monthly, Year = 2026, Month = 12 };

    [Theory]
    // 03:00 UTC on 1 December: already December in Zagreb (04:00), still 30 November in New York (22:00).
    [InlineData("Europe/Zagreb", true)]
    [InlineData("America/New_York", false)]
    public void MonthFollowsTheConfiguredTimeZone(string timeZoneId, bool expectedAllowed)
    {
        var rule = new MonthlyRule(new OperatorCalendar(TimeZoneInfo.FindSystemTimeZoneById(timeZoneId)));

        var decision = rule.Decide(DecemberPass, new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc));

        Assert.Equal(expectedAllowed, decision.Allowed);
    }
}
