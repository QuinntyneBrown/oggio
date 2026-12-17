using System.Text.RegularExpressions;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public static class EventPage
{
    public static string Slug(Listing item)
    {
        var title = item.OriginalOccurrence?.Title ?? item.Title;
        var words = Regex.Replace((title + "-" + item.Venue).ToLowerInvariant(), "[^a-z0-9]+", "-");
        var prefix = words[..Math.Min(words.Length, 90)].Trim('-');
        return (prefix.Length == 0 ? "event" : prefix) + "-" + Verification.EventId(item)[..Verification.ShortId];
    }

    public static bool Visible(Listing item, DateTimeOffset now) => now < item.End.AddMonths(1);

    public static bool Valid(string key, string value) => EventFields.Valid(key, value);
}
