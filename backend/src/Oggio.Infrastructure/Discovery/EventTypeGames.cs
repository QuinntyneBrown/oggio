using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    // A reviewed single-venue EventON archive can contain an entire season.
    // Match the category, policy, visible clock and calendar timestamps on
    // the same card. Do not request ticket links, exports or player pages.
    private static Listing[] EventTypeGames(Source source, IDocument page, IEnumerable<string> topics)
    {
        if (CalendarIndex.Restricted(page) || source.AccompaniedTeamGames == null ||
            source.Venues.Count != 1 || page.QuerySelector("base[href]") != null ||
            page.QuerySelectorAll("link[rel=canonical]").Any(a => a.GetAttribute("href") != source.Url.AbsoluteUri) ||
            page.QuerySelectorAll("h1") is not [var heading] || !Shown(heading) ||
            WordsIn(heading).Split(" : ") is not ["Event Type", var sport] || !topics.Contains(sport) ||
            source.Url.AbsolutePath.Trim('/').Split('/') is not ["event-type", var slug] ||
            sport.ToLowerInvariant().Replace(' ', '-') != slug ||
            page.Body is not { } body || !body.ClassList.Contains("tax-event_type") ||
            !body.ClassList.Contains("term-" + slug))
            throw new InvalidDataException("Unexpected arena category.");

        var cards = body.QuerySelectorAll(".eventon_list_event.evo_eventtop");
        if (cards.Length is 0 or > 256) throw new InvalidDataException("Missing or oversized arena calendar.");
        var links = CalendarIndex.Links(page, source.Url, source.Url, "/events/")
            .Where(l => l.Url.Query.Length == 0 && l.Anchor.Matches(".evo_event_schema a[itemprop=url]"))
            .ToArray();
        var byCard = links.ToLookup(l => l.Anchor.Closest(".eventon_list_event"));
        var byUrl = links.ToLookup(l => l.Url);
        var games = new List<Listing>();
        foreach (var group in cards.GroupBy(c => c.Id))
        {
            if (group.ToArray() is not [var card] || group.Key is not { Length: > 0 and <= 80 } ||
                byCard[card].ToArray() is not [var link] || byUrl[link.Url].Count() != 1 ||
                !card.Matches(".scheduled.event.no_et[itemscope]") ||
                card.GetAttribute("itemtype") is not ("http://schema.org/Event" or "https://schema.org/Event") ||
                card.QuerySelectorAll(".evo_event_schema script[type='application/ld+json']") is not [var data] ||
                data.TextContent.Length is 0 or > 16384) continue;
            try
            {
                using var script = JsonDocument.Parse(data.TextContent, new() { AllowDuplicateProperties = false });
                if (TeamGame(source, sport, card, link.Url, script.RootElement) is { } game) games.Add(game);
            }
            catch (JsonException) { /* A broken card cannot supply a verified start. */ }
        }
        return [.. games];
    }

    private const string HiddenParts = "[hidden],[aria-hidden=true],template,del,s,strike";
    private static bool Shown(IElement element) =>
        element.Closest(HiddenParts) == null && element.QuerySelector(HiddenParts) == null;

    [GeneratedRegex(@"\b(?:puck drop|kick[ -]?off|tip[ -]?off|first pitch|game starts?) at (\d{1,2}:\d\d [ap]m)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OpeningPlay();

    private static Listing? TeamGame(Source source, string sport, IElement card, Uri url, JsonElement data)
    {
        string? Field(string key) => data.ValueKind == JsonValueKind.Object && data.TryGetProperty(key, out var value) &&
            value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (Field("@type") != "Event" || Field("@id") != card.Id || Field("url") != url.AbsoluteUri ||
            card.QuerySelectorAll(".evo_event_schema") is not [var schema] ||
            schema.QuerySelectorAll("[itemprop=url]") is not [var canonical] ||
            canonical.GetAttribute("href") != url.AbsoluteUri ||
            schema.QuerySelectorAll("[itemprop=eventStatus]") is not [var status] ||
            status.GetAttribute("content") != Field("eventStatus") ||
            schema.QuerySelectorAll("[itemprop=eventAttendanceMode]") is not [var mode] ||
            mode.GetAttribute("itemtype") != Field("eventAttendanceMode") ||
            Field("eventStatus") != "https://schema.org/EventScheduled" ||
            Field("eventAttendanceMode") != "https://schema.org/OfflineEventAttendanceMode" ||
            Field("name") is not { Length: >= 7 and <= 240 } title ||
            !title.Contains(" vs ", StringComparison.OrdinalIgnoreCase) || Field("description") is not { } detail ||
            data.TryGetProperty("location", out _) || data.TryGetProperty("offers", out _) ||
            card.QuerySelectorAll(".evcal_event_title[itemprop=name]") is not [var name] ||
            card.QuerySelectorAll(".eventon_desc_in[itemprop=description]") is not [var info] ||
            card.QuerySelectorAll(".evo_start") is not [var day] ||
            card.QuerySelectorAll(".evo_eventcard_time_t") is not [var clock] ||
            !new[] { name, info, day, clock }.All(Shown) || WordsIn(name) != title ||
            WordsIn(info) != string.Join(' ', WebUtility.HtmlDecode(detail).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) ||
            !info.QuerySelectorAll("a[href]").Any(a => a.GetAttribute("href") == source.AccompaniedTeamGames!.AbsoluteUri) ||
            !info.QuerySelectorAll("p").Any(p => WordsIn(p).Contains("ticket", StringComparison.OrdinalIgnoreCase) &&
                p.QuerySelectorAll("a[href]").Any(a => Facts.PublicLink(a.GetAttribute("href")))) ||
            OpeningPlay().Matches(WordsIn(info)) is not [var play] ||
            Field("startDate") is not { Length: >= 19 and <= 25 } raw ||
            card.QuerySelectorAll("meta[itemprop=startDate]") is not [var meta] ||
            meta.GetAttribute("content") != raw ||
            card.GetAttribute("data-time")?.Split('-') is not [var seconds, _] ||
            !long.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var epoch)) return null;

        var culture = CultureInfo.InvariantCulture;
        // This calendar may omit the leading zero on the numeric UTC offset.
        var stamp = raw[^5] is '-' or '+' ? raw.Insert(raw.Length - 4, "0") : raw;
        if (!DateTimeOffset.TryParseExact(stamp, "yyyy-M-d'T'HH:mmzzz", culture, DateTimeStyles.None, out var start) ||
            start.ToUnixTimeSeconds() != epoch || Facts.ParseDate(start.ToString("s", culture), source.Zone) != start ||
            !WordsIn(day).Equals(start.ToString("dd MMM", culture), StringComparison.OrdinalIgnoreCase) ||
            !WordsIn(clock).Equals(start.ToString("h:mmtt", culture), StringComparison.OrdinalIgnoreCase) ||
            !play.Groups[1].Value.Equals(start.ToString("h:mm tt", culture), StringComparison.OrdinalIgnoreCase)) return null;
        var venue = source.Venues.Keys.Single();
        var text = WordsIn(card);
        if (Unavailable(text) || AgeLimited(text) || !InPerson(text, venue)) return null;
        // The calendar's administrative end is deliberately hidden ("no_et").
        // A game can go into overtime. Leave the return time open.
        return Session(source, title, venue, url.AbsoluteUri, start.ToUniversalTime(), venue,
            "Live sports · " + sport, 0) is { } game
            ? game with { Audience = "Children with an adult · check ticket requirements" } : null;
    }
}
