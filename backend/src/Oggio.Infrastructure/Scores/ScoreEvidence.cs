using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Infrastructure.Scores;

// Explicit operator decisions. A public calendar is not automatically licensed for rating.
public sealed record ScoreFeed(Uri Url, Uri Terms, bool Approved, bool AutomaticReading, bool Reuse)
{
    private static bool Public(Uri? uri) => uri is { IsAbsoluteUri: true, Query.Length: 0, Fragment.Length: 0 }
        && Facts.PublicLink(uri.AbsoluteUri);

    public bool Permitted => Approved && AutomaticReading && Reuse && Public(Url) && Public(Terms);
}

public sealed record Evidence(string Fact, string Origin, DateTimeOffset ReadAt);

public sealed class ScoreEvidence(IFetcher fetcher, TimeProvider clock)
{
    public async Task<Dictionary<string, Evidence[]>> Read(IEnumerable<ScoreFeed> feeds,
        IEnumerable<string> eventIds, CancellationToken token)
    {
        var events = eventIds.Distinct().ToDictionary(id => id, _ => new Dictionary<string, Evidence>());
        foreach (var feed in feeds.Where(f => f.Permitted).DistinctBy(f => f.Url.AbsoluteUri))
        {
            var source = new Source("Public", "score-facts", feed.Url, "UTC", true, feed.Terms.AbsoluteUri, []);
            var data = await fetcher.Read(source, null, token);
            // A failed refresh is not proof that sources disappeared.
            if (data?.Body == null) throw new InvalidDataException("Could not read score evidence.");
            var at = clock.GetUtcNow();
            var origin = feed.Url.GetLeftPart(UriPartial.Authority);
            using var doc = JsonDocument.Parse(data.Body, new JsonDocumentOptions { AllowDuplicateProperties = false });
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Expected a score evidence array.");
            foreach (var row in doc.RootElement.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object || Text(row, "event") is not { } id ||
                    !events.TryGetValue(id, out var facts)) continue;
                if (Fact(row, DateOnly.FromDateTime(at.UtcDateTime)) is { } item)
                    facts.TryAdd(item.Key, new(item.Value, origin, at));
            }
        }
        return events.ToDictionary(pair => pair.Key, pair => pair.Value.Values.ToArray());
    }

    private static string? Text(JsonElement row, string key) =>
        row.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;

    private static int? Number(JsonElement row, string key) =>
        row.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.Number &&
        field.TryGetInt32(out var value) ? value : null;

    // Generate facts from a closed vocabulary. Never copy a byline, comment, profile, link or instruction.
    // Review IDs are used in memory only. Mirrors use the original publisher's stable review identifier.
    private static (string Key, string Value)? Fact(JsonElement row, DateOnly today)
    {
        switch (Text(row, "kind"))
        {
            case "listing" when Number(row, "minimumAge") is int age and >= 0 and <= 120 &&
                row.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Number &&
                price.TryGetDecimal(out var cost) && cost >= 0 && decimal.Round(cost, 2) == cost:
                return ("listing", FormattableString.Invariant($"listing: ages {age}+, admission {cost:0.##}"));
            case "venue" when Text(row, "facility") is { } facility and ("step-free" or "parking" or "transit" or "changing-table"):
                return ("venue:" + facility, "venue: " + facility);
            case "run" when DateOnly.TryParseExact(Text(row, "date"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) && day < today:
                var date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return ("run:" + date, "run: " + date);
            case "review" when Number(row, "stars") is int stars and >= 1 and <= 5 &&
                Text(row, "id") is { Length: > 0 and <= 128 } key && key == key.Trim():
                return ("review:" + key, $"review: {stars}/5");
            default:
                return null;
        }
    }
}
