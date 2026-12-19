using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public sealed record CarouselPreview(string Title, string Note, string Coverage, PickedEvent[] Events, SampleCheck? Sample = null)
{
    private const string All = "Visibility rules off · All published matches";
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Toronto).DateTime;

    /// <summary>Every card of a carousel from tags or from a query, in the order families see them (L2-412 criterion 8).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PreviewItem[]? Items { get; init; }

    private const string SampleHome = "Fictional Toronto household · ages 5 and 8 · 30 min drive · lunch noon–1 PM";

    // A carousel from tags or from a query. With the visibility rules on, the events and films are the sample household's (L2-249).
    internal static CarouselPreview Sourced(CarouselDraft draft, IReadOnlyList<CarouselEvent> events, CarouselSources.Found? found, DateOnly today, bool filter)
    {
        var title = string.IsNullOrWhiteSpace(draft.Title) ? "Untitled carousel" : draft.Title.Trim();
        var note = draft.Note.Trim();
        if (found == null)
            return new(title, note, draft.Kind == "tags" ? "Choose a tag to see the carousel." :
                draft.Query is { Length: > 0 } ? "Fix the query to see the carousel." : "Enter a query to see the carousel.", []) { Items = [] };
        var byId = events.ToDictionary(e => e.Card.Id, e => e.Card);
        found = found with { Events = [.. found.Events.Where(id => byId.TryGetValue(id, out var card) && (!filter || card.Facts is { Reason: null }))] };
        if (filter) found = CarouselSources.Take(found, draft.Limit!.Value);
        var counted = CarouselSources.Counted(draft, found, out var one);
        var verb = draft.Kind == "tags" ? (one ? "carries" : "carry") + (draft.Tags!.Length == 1 ? " this tag." : " these tags.") : one ? "matches." : "match.";
        var stamp = filter && events.Count > 0 ? " · " + events[0].Card.Facts!.CheckedAt + " local" : "";
        var cards = found.Events.Select(id => byId[id]).ToArray();
        var lists = new[]
        {
            cards.Select(e => new PreviewItem("event", e.Id, e.Title, $"{e.Day} · {e.Time} · {e.Venue}", e.Photo)).ToArray(),
            found.Films.Select(f => new PreviewItem("film", AdminTags.FilmId(f.Id), f.Title, CarouselSources.FilmLine(f, today), f.Poster.Length > 0 ? f.Poster : null)).ToArray(),
            found.Restaurants.Select(r => new PreviewItem("restaurant", ItemTagStore.Id(r.Id), r.Card.Name, CarouselSources.PlaceLine(r.Card), r.Card.Cover?.Src)).ToArray()
        };
        int[] next = [0, 0, 0];
        var items = CarouselTurns.Order(lists[0].Length, lists[1].Length, lists[2].Length).Select(kind => lists[kind][next[kind]++]).ToArray();
        return new(title, note, (filter ? SampleHome + stamp + ". " : "") + counted + " " + verb, cards) { Items = items };
    }

    /// <summary>The collection each event came from, by event ID. Only Admin sees it (L2-331 criterion 8).</summary>
    public IReadOnlyDictionary<string, string>? From { get; init; }

    // What the sample household of L2-249 would see today. Its facts say why an event is left out.
    internal static CarouselPreview Combined(CarouselDraft draft, IReadOnlyList<CarouselEvent> events, CollectionLineup[] lists, bool filter)
    {
        var title = string.IsNullOrWhiteSpace(draft.Title) ? "Untitled carousel" : draft.Title.Trim();
        var note = draft.Note.Trim();
        if (draft.Collections is not { Length: > 0 }) return new(title, note, "Choose a collection to see the carousel.", []);
        var byId = events.ToDictionary(e => e.Card.Id, e => e.Card);
        var order = CollectionMix.Combine([.. lists.Select(list => list.EventIds
            .Where(id => byId.TryGetValue(id, out var card) && (!filter || card.Facts is { Reason: null })).ToArray())],
            draft.Combine!, filter ? draft.Limit!.Value : int.MaxValue);
        if (!filter)
            return new(title, note, All, [.. order.Select(x => byId[x.Id])])
            {
                From = order.ToDictionary(x => x.Id, x => lists[x.From].Name)
            };
        var left = lists.SelectMany(list => list.EventIds).Select(byId.GetValueOrDefault)
            .FirstOrDefault(e => e?.Facts?.Reason is { } reason && !reason.StartsWith("Different day", StringComparison.Ordinal));
        var stamp = events.Count > 0 ? " · " + events[0].Card.Facts!.CheckedAt + " local" : "";
        return new(title, note, $"Fictional Toronto household · ages 5 and 8 · 30 min drive · lunch noon–1 PM{stamp}. " +
            (order.Length == 1 ? "1 event qualifies today." : $"{order.Length} events qualify today.") +
            (left == null ? "" : $" {left.Title} is left out: {left.Facts!.Reason}"), [.. order.Select(x => byId[x.Id])])
        {
            From = order.ToDictionary(x => x.Id, x => lists[x.From].Name)
        };
    }

    internal static CarouselPreview Build(CarouselDraft draft, IReadOnlyList<CarouselEvent> events,
        DateTimeOffset now, Catalog catalog, ITravel travel, bool filter)
    {
        var title = string.IsNullOrWhiteSpace(draft.Title) ? "Untitled carousel" : draft.Title.Trim();
        var note = draft.Note.Trim();
        if (draft.Kind == "editorial")
        {
            var byId = events.ToDictionary(e => e.Card.Id, e => e.Card);
            var chosen = draft.EventIds.Where(byId.ContainsKey).Select(id => byId[id]).ToArray();
            if (!filter) return new(title, note, All, chosen);
            return new(title, note, chosen.Length == 0 ? "Add events to see the carousel." :
                "All chosen events. Families see the ones on today that suit them, from 3 events.", chosen,
                SampleCheck.Summary(draft, chosen, now));
        }

        var today = Local(now);
        var origin = catalog.Places["Toronto"];
        var week = events.Where(e => !filter || e.Start >= now && Local(e.Start) < today.AddDays(7))
            .Select(e => new CarouselOption(e, Local(e.Start), e.Listing == null ? null : travel.Minutes(origin, e.Listing, false)))
            .ToArray();

        if (draft.Kind == "personal")
        {
            var cards = ForSample(week, draft.Signal, now, origin, catalog, filter);
            if (!filter) return new(Fill(title), Fill(note), All + " · Sample family", cards);
            var coverage = cards.Length == 0 ? "No events match the sample family this week. Families who match see it when 3 events do."
                : "Maya, Luca, Leo (8) and Ada (5) in Toronto. Their saved event and sitter booking are made up.";
            return new(Fill(title), Fill(note), "Sample family · " + coverage, cards);
        }

        if (filter && draft.Rule == "familyFavourites" && !week.Any(e => e.Event.Card.Score.HasValue))
            return new(title, note, "0 matches. No Oggio scores are available for the next 7 days.", []);

        var matches = draft.Rule == "thisWeekend"
            ? ForSample(week, "thisWeekend", now, origin, catalog, filter)
            : CarouselOption.Automatic(week, draft.Rule, now);
        if (!filter) return new(title, note, All, matches);
        var count = matches.Length == 1 ? "1 event" : $"{matches.Length} events";
        var distance = draft.Rule is "free" or "closeToHome" ? " Travel is from central Toronto." : "";
        return new(title, note, $"{count} in the next 7 days.{distance}", matches);
    }

    // Only this fictional family is used. Its saved event is a jazz show, and its sitter came last Friday.
    private static string Fill(string text) => text.Replace("{name}", "Leo").Replace("{interest}", "dinosaurs")
        .Replace("{children}", "Leo and Ada").Replace("{ages}", "8 and 5").Replace("{faith}", "Christian")
        .Replace("{saved}", "Family jazz hour").Replace("{when}", "last Friday");

    private static PickedEvent[] ForSample(CarouselOption[] week, string? signal, DateTimeOffset now, Place home, Catalog catalog, bool filter)
    {
        var answers = new Dictionary<string, string[]>
        {
            ["travel"] = ["30"], ["name"] = ["Maya"], ["partner-name"] = ["Luca"],
            ["partner-interests"] = ["Live music"]
        };
        answers["child1-name"] = ["Leo"];
        answers["child1-age"] = ["8"];
        answers["child1-interests"] = ["Dinosaurs"];
        answers["child2-name"] = ["Ada"];
        answers["child2-age"] = ["5"];
        var family = new Household(answers, home);
        var faith = catalog.Faiths["Christian"];
        var tags = new FaithPreference(faith.Keywords);
        var today = Local(now).Date;
        var weekend = WeekendWindow.Dates(DateOnly.FromDateTime(today));
        var available = week.Where(e => e.Event.Listing is { } listing && signal switch
        {
            "personInterest" => listing.Interests.Contains("Dinosaurs"),
            "childrenTogether" or "goodFits" => true,
            "faith" => tags.Adjustment(listing.Title, e.LocalStart, e.LocalStart) > 0,
            "somethingYouSaved" => listing.Interests.Contains("Live music"),
            "aNightOut" => e.LocalStart.Hour >= 17 && listing.MinAge >= 16,
            "thisWeekend" => weekend.Contains(DateOnly.FromDateTime(e.LocalStart)),
            _ => false
        }).ToArray();
        var cards = available.ToDictionary(e => e.Event.Listing!, e => e.Event.Card);
        var candidates = available.Select(e => new Candidate(e.Event.Listing!, e.Minutes!.Value));
        var ranked = Ranking.ForCarousel(family, now, candidates, null, faith, sitter: signal == "aNightOut", includeAll: !filter)
            .Where(e => !filter || signal != "thisWeekend" || e.Confidence is "Likely" or "Verified")
            .OrderByDescending(e => e.Score).ThenBy(e => e.Event.Start).ThenBy(e => cards[e.Event].Id, StringComparer.Ordinal)
            .Select(e => cards[e.Event]);
        if (!filter && signal == "thisWeekend")
            ranked = ranked.Concat(week.Where(x => x.Event.Listing == null && weekend.Contains(DateOnly.FromDateTime(x.LocalStart)))
                .Select(x => x.Event.Card));
        return [.. ranked];
    }
}

// Use the same catalogue fields for unfiltered automatic rows and their preview, including events without a feed listing.
internal sealed record CarouselOption(CarouselEvent Event, DateTime LocalStart, int? Minutes)
{
    internal static PickedEvent[] Automatic(IEnumerable<CarouselOption> events, string? rule, DateTimeOffset now)
    {
        var matches = events.Where(e => rule switch
        {
            "thisMorning" => e.LocalStart.Hour < 12,
            "thisAfternoon" => e.LocalStart.Hour is >= 12 and < 17,
            "thisEvening" => e.LocalStart.Hour >= 17,
            "free" => e.Event.Listing?.Price == 0,
            "closeToHome" => e.Minutes <= 15,
            "familyFavourites" => e.Event.Card.Score >= 85,
            "newOnOggio" => e.Event.Listing?.FirstSeen > now.AddHours(-24),
            _ => false
        });
        return matches.OrderBy(e => rule switch
        {
            "free" or "closeToHome" => (double?)e.Minutes,
            "familyFavourites" => -e.Event.Card.Score,
            "newOnOggio" => -(double)e.Event.Listing!.FirstSeen!.Value.ToUnixTimeSeconds(),
            _ => 0
        }).ThenBy(e => e.Event.Start).ThenBy(e => e.Event.Card.Id, StringComparer.Ordinal)
            .Select(e => e.Event.Card).ToArray();
    }
}
