using System.Globalization;
using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api;

public sealed record ManualEvent(string Title = "", string Activity = "", string Organiser = "",
    string Summary = "", string Description = "", string Date = "", string Start = "", string End = "",
    bool Weekly = false, string Until = "", string Venue = "", string Address = "", string Area = "",
    string Setting = "", int? MinAge = null, int? MaxAge = null, decimal? Price = null, string Booking = "")
{
    internal Listing[] Occurrences(Catalog catalog, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 80 || string.IsNullOrWhiteSpace(Venue) ||
            string.IsNullOrWhiteSpace(Organiser) || string.IsNullOrWhiteSpace(Summary) || string.IsNullOrWhiteSpace(Activity))
            throw new ArgumentException("Add a title, activity, organiser, summary and venue.");
        if (Place.Find(Area, catalog) is not { } place) throw new ArgumentException("Choose a known city or postal area.");
        if (MinAge is null or < 0 || MaxAge is null or > 120 || MaxAge < MinAge)
            throw new ArgumentException("Choose an age range between 0 and 120.");
        if (Price is null or < 0 or > 999999 || decimal.Round(Price.Value, 2) != Price)
            throw new ArgumentException("Enter a price in dollars and cents, or zero for free.");
        if (!Facts.PublicLink(Booking)) throw new ArgumentException("Add a public https:// booking or information link.");
        if (!DateOnly.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var first) ||
            !DateOnly.TryParseExact(Weekly ? Until : Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last) ||
            last < first || last.DayNumber - first.DayNumber > 365 || last.Year >= 9999)
            throw new ArgumentException("Choose a date and repeat for at most one year.");
        var occurrences = new List<Listing>();
        for (var day = first; day <= last; day = day.AddDays(7))
        {
            DateTimeOffset Local(string time) => time.Length == 5 &&
                Facts.ParseDate(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "T" + time, place.Zone) is { } value
                ? value : throw new ArgumentException("Choose a valid local start and end time.");
            var item = new Listing(Title.Trim(), Local(Start), Local(End), Venue.Trim(), place.Latitude, place.Longitude,
                Booking, Price, MinAge.Value, MaxAge.Value, [Activity.Trim()], now, Provider: Organiser.Trim());
            if (item.End <= now || !ListingRules.Passes(item))
                throw new ArgumentException("Check the venue and times. The end must follow the start and be in the future.");
            occurrences.Add(item);
        }
        return [.. occurrences];
    }

    internal Dictionary<string, string> Details()
    {
        var result = new Dictionary<string, string>();
        void Add(string key, object value)
        {
            var (stored, problem) = DetailKeys.Check(key, JsonSerializer.SerializeToElement(value));
            if (problem != null) throw new ArgumentException($"{key}: {problem}");
            if (stored != null) result.Add(key, stored);
        }
        Add("summary", Summary);
        Add("organiser", Organiser);
        Add("address", Address);
        Add("about", Description.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries));
        Add("goodToKnow", new[] { Setting });
        return result;
    }
}
