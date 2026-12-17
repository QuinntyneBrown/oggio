using System.Text.RegularExpressions;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public static class EventPage
{
    public static string Slug(Listing item)
    {
        var words = Regex.Replace((item.Title + "-" + item.Venue).ToLowerInvariant(), "[^a-z0-9]+", "-");
        return words[..Math.Min(words.Length, 90)].Trim('-') + "-" + Verification.EventId(item)[..Verification.ShortId];
    }

    public static bool Visible(Listing item, DateTimeOffset now) => now < item.End.AddMonths(1);

    public static bool Valid(string key, string value) => EventFields.Valid(key, value);
}
