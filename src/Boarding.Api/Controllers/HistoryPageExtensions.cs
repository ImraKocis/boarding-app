using System.Globalization;
using Boarding.Application.Validations.Queries;

namespace Boarding.Api.Controllers;

public static class HistoryPageExtensions
{
    public const string NextBeforeHeader = "X-Next-Before";

    // The body stays a plain array, so clients written before pagination keep working;
    // the cursor for the next page travels in a header, only when there is a next page.
    public static IReadOnlyList<HistoryItem> WithNextBeforeHeader(this HistoryPage page, HttpResponse response)
    {
        if (page.NextBefore is { } next) {
            response.Headers[NextBeforeHeader] = next.ToString(CultureInfo.InvariantCulture);
        }
        return page.Items;
    }
}
