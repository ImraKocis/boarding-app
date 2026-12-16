using System.Globalization;

namespace Boarding.Api;

internal sealed class DemoTimeProvider(string path) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() =>
        DateTimeOffset.Parse(File.ReadAllText(path).Trim(), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
