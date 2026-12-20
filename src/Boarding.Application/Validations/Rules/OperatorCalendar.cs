namespace Boarding.Application.Validations.Rules;

// The operator's local calendar. Taps are stored and compared in UTC; calendar questions such as
// "which month is it?" are answered in the operator's time zone, which comes from configuration.
public sealed class OperatorCalendar(TimeZoneInfo timeZone)
{
    public DateTime ToLocalTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
}
