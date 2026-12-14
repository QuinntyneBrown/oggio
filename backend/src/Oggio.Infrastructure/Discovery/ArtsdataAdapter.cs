using System.Globalization;
using System.Net;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

/// <summary>One shared monthly query for the Canadian Artsdata knowledge graph.</summary>
public sealed class ArtsdataAdapter : IPagedCalendar
{
    public string Format => "artsdata";
    // Use canonical venue identifiers, never title-only geocoding or household coordinates.
    // The extra row is a sentinel. A truncated result cannot replace a complete snapshot.
    private const string Query = """
        PREFIX schema: <http://schema.org/>
        PREFIX xsd: <http://www.w3.org/2001/XMLSchema#>
        SELECT DISTINCT ?name ?start ?end ?kg ?city ?url ?status ?mode ?age ?free WHERE {
          ?e a schema:Event; schema:startDate ?start; schema:name ?name; schema:location ?v; schema:url ?url .
          ?v schema:address/schema:addressLocality ?city .
          ?v schema:sameAs? ?kg . FILTER(STRSTARTS(STR(?kg),"http://kg.artsdata.ca/resource/"))
          FILTER(?start > NOW() && ?start < NOW() + "P31D"^^xsd:duration && STR(?city) IN
            ("Toronto","Toronto ON","North York","Scarborough","Etobicoke","Oakville","Mississauga","Brampton",
             "Vaughan","Markham","Hamilton","Burlington","Ottawa","Gatineau","Calgary","Vancouver","Vancouver BC",
             "Montréal","Montreal","Laval"))
          OPTIONAL { ?e schema:endDate ?end }
          OPTIONAL { ?e schema:eventStatus ?status }
          OPTIONAL { ?e schema:eventAttendanceMode ?mode }
          OPTIONAL { ?e schema:typicalAgeRange ?age }
          OPTIONAL { ?e schema:isAccessibleForFree ?free }
        } ORDER BY ?start LIMIT 3501
        """;

    public Uri Page(Source source, DateOnly first, string? cursor) =>
        new UriBuilder(source.Url) { Query = "query=" + Uri.EscapeDataString(Query) }.Uri;
    public string? NextCursor(string content) => null;

    private static string? Value(JsonElement row, string key, string property = "value") =>
        row.TryGetProperty(key, out var field) ? field.Field(property) : null;

    private static DateTimeOffset? Time(string? text, string zone)
    {
        if (text is not { Length: >= 16 and <= 40 } || text[10] != 'T' ||
            !DateOnly.TryParseExact(text.AsSpan(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return null;
        if (text.EndsWith('Z') || text[^6] is '+' or '-')
        {
            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var instant)) return null;
            return instant.ToUniversalTime();
        }
        return Facts.ParseDate(text, zone);
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var doc = JsonDocument.Parse(content);
        var rows = doc.RootElement.GetProperty("results").GetProperty("bindings");
        if (rows.GetArrayLength() > 3500) throw new InvalidDataException("Incomplete Artsdata calendar.");
        const string prefix = "http://kg.artsdata.ca/resource/";
        var candidates = new List<(Listing Event, bool English)>();
        var unavailable = new HashSet<(string, DateTimeOffset, string)>();
        foreach (var row in rows.EnumerateArray())
        {
            var place = Value(row, "kg");
            if (place == null || !place.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var id = place[prefix.Length..];
            if (!source.Venues.TryGetValue(id, out var venue) || string.IsNullOrWhiteSpace(venue.Name)) continue;
            var zone = Value(row, "city") switch
            {
                "Vancouver" or "Vancouver BC" when venue.Longitude < -120 => "America/Vancouver",
                "Calgary" when venue.Longitude is < -110 and > -116 => "America/Edmonton",
                "Toronto" or "Toronto ON" or "North York" or "Scarborough" or "Etobicoke" or "Oakville" or "Mississauga" or
                "Brampton" or "Vaughan" or "Markham" or "Hamilton" or "Burlington" or "Ottawa" or "Gatineau" or
                "Montréal" or "Montreal" or "Laval" when venue.Longitude is > -81 and < -72 => "America/Toronto",
                _ => null
            };
            var url = Value(row, "url");
            if (zone == null || !Facts.PublicLink(url) || Time(Value(row, "start"), zone) is not { } start) continue;
            var title = WebUtility.HtmlDecode(Value(row, "name"));
            if (Value(row, "status") is not (null or "http://schema.org/EventScheduled" or "https://schema.org/EventScheduled") ||
                Value(row, "mode") is not (null or "http://schema.org/OfflineEventAttendanceMode" or "https://schema.org/OfflineEventAttendanceMode") ||
                Attendance.Unavailable(title))
            {
                unavailable.Add((venue.Name, start, new Uri(url!).AbsoluteUri));
                continue;
            }
            var unknown = !row.TryGetProperty("end", out _);
            var end = unknown ? Facts.NextMidnight(start, zone) : Time(Value(row, "end"), zone);
            var free = bool.TryParse(Value(row, "free"), out var flag) && flag;
            var all = !Attendance.AdultOnly(title!) && Value(row, "age") is (null or "0-" or "0-120") && Attendance.AllAges(title!);
            var item = Facts.Make(source, title, id, url, start, end, price: free ? 0 : null, min: all ? 0 : 18);
            if (item != null)
            {
                candidates.Add((item with
                {
                    Category = "Arts & culture",
                    Provider = "Artsdata",
                    Audience = all ? "All ages" : "Check age limits",
                    UnknownEnd = unknown
                }, Value(row, "name", "xml:lang") == "en"));
            }
        }

        // Language, seating and ticket rows can describe one performance. Never collapse a second showtime.
        foreach (var group in candidates.GroupBy(x => (x.Event.Venue, x.Event.Start, x.Event.Url)))
        {
            if (unavailable.Contains(group.Key)) continue;
            var selected = group.OrderByDescending(x => x.English).ThenBy(x => x.Event.Title.Length)
                .ThenBy(x => x.Event.Title, StringComparer.Ordinal).First().Event;
            var all = group.All(x => x.Event.MinAge == 0);
            yield return selected with
            {
                Price = group.All(x => x.Event.Price == 0) ? 0 : null,
                MinAge = all ? 0 : 18,
                Audience = all ? "All ages" : "Check age limits",
                End = group.Max(x => x.Event.End),
                UnknownEnd = group.Any(x => x.Event.UnknownEnd) || group.Any(x => x.Event.End != selected.End)
            };
        }
    }
}
