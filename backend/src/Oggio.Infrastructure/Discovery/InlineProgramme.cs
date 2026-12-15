using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Some listing pages have a structured event plus a longer visible article.
// Only use the article when it independently identifies the same session at
// a mapped address. No detail page, geocoding service or ticket lookup.
internal sealed partial class InlineProgramme
{
    private readonly Source source;
    private readonly ILookup<string, SchemaAdapter.ScheduledEvent> metadata;
    private readonly ILookup<string, IElement> articles;
    private readonly InterestMatcher? topics;
    private static readonly InterestMatcher Sports = new(["Hockey", "Football", "Basketball"], null);

    public InlineProgramme(Source source, IDocument page, Catalog? catalog, IEnumerable<SchemaAdapter.ScheduledEvent> events)
    {
        this.source = source;
        metadata = events.ToLookup(e => Uri.TryCreate(source.Url, e.Data["url"]?.ToString(), out var uri) ? uri.AbsoluteUri : "");
        articles = page.QuerySelector("base[href]") != null || CalendarIndex.Restricted(page)
            ? Array.Empty<IElement>().ToLookup(_ => "")
            : page.QuerySelectorAll("article a[href]").Where(a =>
                a.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) != true)
                .ToLookup(a => Uri.TryCreate(source.Url, a.GetAttribute("href"), out var uri) ? uri.AbsoluteUri : "");
        // General title keywords such as "splash" are ambiguous in prose.
        if (catalog != null) topics = new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords);
    }

    public Listing? Check(Listing item)
    {
        if (!source.Venues.TryGetValue(item.Venue, out var venue) || venue.Street == null) return item;
        if (metadata[item.Url].ToArray() is not [var record] ||
            record.Location["name"]?.ToString() != item.Venue || record.Location["address"] is not JsonObject address ||
            address["streetAddress"]?.ToString() != venue.Street) return null;
        var links = articles[item.Url];
        if (links.Any(IsCard)) return CompactGame(item, record.Data, links);
        var evidence = new HashSet<(string Text, string Price)>();
        foreach (var article in links)
        {
            if (article.QuerySelectorAll("h3") is not [var header] || WordsIn(header) != item.Title ||
                header.PreviousElementSibling is not { } times || !Agrees(item, WordsIn(times)) ||
                UnavailableIn(article)) return null;
            // Compact cards can repeat the title and time without a description.
            if (header.NextElementSibling == null) continue;
            if (header.NextElementSibling is not { LocalName: "p", NextElementSibling: { } facts } paragraph ||
                facts.Children is not [var place, var separator, var price] || WordsIn(place) != item.Venue ||
                WordsIn(separator) != "·") return null;
            evidence.Add((WordsIn(paragraph), WordsIn(price)));
        }
        if (evidence.Count == 0) return item;
        if (evidence.ToArray() is not [var ad] || ad.Text.Length is 0 or > 2048 ||
            !InPerson(ad.Text, item.Venue) || AdultOnly(ad.Text) && item.MinAge < AdultMinimum(ad.Text) ||
            item.MinAge < 18 && AgeLimited(ad.Text) && Minimum(ad.Text) != item.MinAge) return null;
        if (AdultOnly(ad.Text) || Summary(item, record.Data) is not { } summary) return item;
        // A family spectator game needs both an explicit invitation and
        // separate adult and child/youth admission. Never apply a discounted
        // youth fare to all teenagers or treat a range as a flat fee.
        if (Opponents().IsMatch(item.Title) && FamilyGame().IsMatch(summary) && FamilyGame().IsMatch(ad.Text) &&
            !AgeLimited(summary) && !AgeLimited(ad.Text) && SeparateFares().IsMatch(ad.Price) &&
            Sports.InFields([summary]) is [var sport] && Sports.InFields([ad.Text]).SequenceEqual([sport]))
            return item with { MinAge = 0, Audience = "Family", Price = null, Category = $"Live sports · {sport}" };

        if (Minimum(summary) is not { } minimum || Minimum(ad.Text) != minimum) return item;
        var categories = topics?.InFields([summary]).Intersect(topics.InFields([ad.Text])).ToArray() ?? [];
        var cost = TicketPrices.Read(ad.Price);
        var priceAgrees = cost != null && cost.Minimum == cost.Maximum && cost.Extras == null &&
            FlatPrice(ad.Text, ad.Price) && FlatPrice(summary, ad.Price) &&
            (record.Data["offers"] == null || item.Price != null) &&
            (item.Price == null || item.Price == cost.Minimum);
        return item with
        {
            MinAge = minimum, Audience = $"Ages {minimum}+", Price = priceAgrees ? cost!.Minimum : null,
            Category = categories.Length > 0 ? string.Join(" · ", categories) : item.Category
        };
    }

    private static string? Summary(Listing item, JsonObject data) =>
        data["typicalAgeRange"] == null && data["eventStatus"] != null &&
        data["eventAttendanceMode"] != null && item.MaxAge == 120 &&
        data["description"]?.ToString() is { Length: > 0 and <= 2048 } summary &&
        !Unavailable(summary) && InPerson(summary, item.Venue) && !AgeLimited(item.Title) && !AdultOnly(summary)
            ? summary : null;

    private static bool IsCard(IElement link) => link.ParentElement?.ClassList.Contains("ev-card") == true;

    // Compact cards show a local start and ticket tiers, but no end or age paragraph.
    // Use a complete scheduled game from the same page. Every copy of the card
    // must agree, including the separate mobile layout.
    private Listing? CompactGame(Listing item, JsonObject data, IEnumerable<IElement> cards)
    {
        if (Summary(item, data) is not { } summary || summary.TrimEnd().EndsWith('…') ||
            summary.TrimEnd().EndsWith("...", StringComparison.Ordinal) || !Opponents().IsMatch(item.Title) ||
            !FamilyGame().IsMatch(summary) || AgeLimited(summary) || Sports.InFields([summary]) is not [var sport] ||
            item.Price != null || item.UnknownEnd) return null;
        var start = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.Start, source.Zone);
        var end = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.End, source.Zone);
        if (start.Date != end.Date || start.Second != 0 || end.Second != 0) return null;
        var date = start.ToString("MMM d", CultureInfo.InvariantCulture);
        var clock = start.ToString("ddd, MMM d · h:mm tt", CultureInfo.InvariantCulture);
        string? tier = null;
        foreach (var link in cards)
        {
            if (!IsCard(link) || link.QuerySelectorAll("h3") is not [var header] || WordsIn(header) != item.Title ||
                link.QuerySelectorAll(".event-badge") is not [var badge] || WordsIn(badge) != date ||
                link.QuerySelectorAll(".event-tag") is not [var tag] || WordsIn(tag) != "Sports & fitness" ||
                link.QuerySelectorAll("p.event-meta") is not [var time, var place] ||
                WordsIn(time) != clock || WordsIn(place) != item.Venue ||
                link.QuerySelectorAll(".ev-foot-price") is not [var price]) return null;
            var text = WordsIn(link.ParentElement!);
            var fare = WordsIn(price);
            if (!SeparateFares().IsMatch(fare) || tier != null && tier != fare ||
                Unavailable(text) || !InPerson(text, item.Venue) || AgeLimited(text)) return null;
            tier = fare;
        }
        return item with { MinAge = 0, Audience = "Family", Price = null, Category = $"Live sports · {sport}" };
    }

    private static bool FlatPrice(string text, string price) =>
        text.Count(c => c == '$') == 1 && !ConditionalFee().IsMatch(text) &&
        ParticipantPrice().Match(text) is { Success: true } fee && fee.Groups[1].Value == price;

    private static int? Minimum(string value)
    {
        var matches = AgeFloor().Matches(value);
        if (matches.Count != 1 || AgeLimited(AgeFloor().Replace(value, "")) ||
            !int.TryParse(matches[0].Groups[1].Value, out var min) || min is < 1 or > 17) return null;
        return min;
    }

    private bool Agrees(Listing item, string display)
    {
        var start = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.Start, source.Zone);
        var end = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.End, source.Zone);
        if (start.Date != end.Date || start.Second != 0 || end.Second != 0) return false;
        var suffix = start.Day is 11 or 12 or 13 ? "th" :
            (start.Day % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        var expected = start.ToString("dddd, MMMM d", CultureInfo.InvariantCulture) + suffix + " " +
            start.ToString("h:mmtt", CultureInfo.InvariantCulture) + " – " + end.ToString("h:mmtt", CultureInfo.InvariantCulture);
        return display == expected;
    }

    [GeneratedRegex(@"\bages?\s+([1-9]\d?)\s*\+(?!\s*(?:months?|weeks?|mos?|days?)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AgeFloor();
    [GeneratedRegex(@"(\$\d{1,4}(?:\.\d\d)?) per participant(?=\s*(?:[.!]|\z|[\p{So}\uD800-\uDBFF]))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ParticipantPrice();
    [GeneratedRegex(@"\b(?:from|starting at|as low as)\s*\$|\b(?:tax(?:es)?|hst|gst|fees?|surcharges?|discounts?|deposit|members?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConditionalFee();
    [GeneratedRegex(@"\S+ (?:versus|vs\.?) \S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Opponents();
    [GeneratedRegex(@"\bfamily[ -]friendly\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilyGame();
    [GeneratedRegex(@"\A\$\d{1,4}(?:\.\d\d)? adults?, \$\d{1,4}(?:\.\d\d)? (?:youth|children)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SeparateFares();
}
