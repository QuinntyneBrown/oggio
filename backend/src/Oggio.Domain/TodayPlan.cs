using System.Security.Cryptography;
using System.Text;
namespace Oggio.Domain;

// A one-off plan made from a pick. It holds the listing's public facts and the one-way trip, and
// reserves the household's time on its own date only. Nothing about the household is copied.
public sealed record TodayPlan(Guid Id, string Title, string Venue, DateOnly Date, DateTimeOffset Start,
    DateTimeOffset End, string EventId, string Url, int Minutes)
{
    public const int Limit = 5;

    // Names one occurrence the way duplicate feeds are merged: by title, start and venue.
    public static string EventIdOf(Listing item)
    {
        var (title, start, venue) = Verification.Key(item);
        var key = FormattableString.Invariant($"{title}\n{start.UtcTicks}\n{venue}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }

    // The family leaves home before the plan and is back after it. Another trip must fit outside both legs.
    public bool Overlaps(DateTimeOffset leave, DateTimeOffset back) =>
        leave < End.AddMinutes(Minutes) && back > Start.AddMinutes(-Minutes);
}
