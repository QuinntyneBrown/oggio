using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Api;

public sealed record CarouselPreview(string Title, string Note, string Coverage, PickedEvent[] Events, SampleCheck? Sample = null)
{
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Toronto).DateTime;

    internal static CarouselPreview Build(CarouselDraft draft, IReadOnlyList<CarouselEvent> events,
        DateTimeOffset now, Catalog catalog, ITravel travel)
    {
        var title = string.IsNullOrWhiteSpace(draft.Title) ? "Untitled carousel" : draft.Title.Trim();
        var note = draft.Note.Trim();
        if (draft.Kind == "editorial")
        {
            var byId = events.ToDictionary(e => e.Card.Id, e => e.Card);
            var chosen = draft.EventIds.Where(byId.ContainsKey).Select(id => byId[id]).ToArray();
            return new(title, note, chosen.Length == 0 ? "Add events to see the carousel." :
                "All chosen events. Families see the ones on today that suit them, from 3 events.", chosen,
                SampleCheck.Summary(draft, chosen, now));
        }

        var today = Local(now);
        var origin = catalog.Places["Toronto"];
        var week = events.Where(e => e.Start >= now && Local(e.Start) < today.AddDays(7))
            .Select(e => new Option(e, Local(e.Start), e.Listing == null ? null : travel.Minutes(origin, e.Listing, false)))
            .ToArray();

        if (draft.Kind == "personal")
        {
            var cards = ForSample(week, draft.Signal, now, origin, catalog);
            var coverage = cards.Length == 0 ? "No events match the sample family this week. Families who match see it when 3 events do."
                : "Maya, Luca, Leo (8) and Ada (5) in Toronto. Their saved event and sitter booking are made up.";
            return new(Fill(title), Fill(note), "Sample family · " + coverage, cards);
        }

        if (draft.Rule == "familyFavourites" && !week.Any(e => e.Event.Card.Score.HasValue))
            return new(title, note, "0 matches. No Oggio scores are available for the next 7 days.", []);

        var matches = draft.Rule == "thisWeekend"
            ? ForSample(week, "thisWeekend", now, origin, catalog)
            : Automatic(week, draft.Rule, now);
        var count = matches.Length == 1 ? "1 event" : $"{matches.Length} events";
        var distance = draft.Rule is "free" or "closeToHome" ? " Travel is from central Toronto." : "";
        return new(title, note, $"{count} in the next 7 days.{distance}", matches);
    }

    private sealed record Option(CarouselEvent Event, DateTime LocalStart, int? Minutes);

    private static PickedEvent[] Automatic(Option[] week, string? rule, DateTimeOffset now)
    {
        var matches = week.Where(e => rule switch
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

    // Only this fictional family is used. Its saved event is a jazz show, and its sitter came last Friday.
    private static string Fill(string text) => text.Replace("{name}", "Leo").Replace("{interest}", "dinosaurs")
        .Replace("{children}", "Leo and Ada").Replace("{ages}", "8 and 5").Replace("{faith}", "Christian")
        .Replace("{saved}", "Family jazz hour").Replace("{when}", "last Friday");

    private static PickedEvent[] ForSample(Option[] week, string? signal, DateTimeOffset now, Place home, Catalog catalog)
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
        var sunday = today.AddDays((7 - (int)today.DayOfWeek) % 7);
        var available = week.Where(e => e.Event.Listing is { } listing && signal switch
        {
            "personInterest" => listing.Interests.Contains("Dinosaurs"),
            "childrenTogether" or "goodFits" => true,
            "faith" => tags.Adjustment(listing.Title, e.LocalStart, e.LocalStart) > 0,
            "somethingYouSaved" => listing.Interests.Contains("Live music"),
            "aNightOut" => e.LocalStart.Hour >= 17 && listing.MinAge >= 16,
            "thisWeekend" => e.LocalStart.Date > today && e.LocalStart.Date <= sunday &&
                e.LocalStart.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            _ => false
        }).ToArray();
        var cards = available.ToDictionary(e => e.Event.Listing!, e => e.Event.Card);
        var candidates = available.Select(e => new Candidate(e.Event.Listing!, e.Minutes!.Value));
        return Ranking.ForCarousel(family, now, candidates, null, faith, sitter: signal == "aNightOut")
            .Where(e => signal != "thisWeekend" || e.Confidence is "Likely" or "Verified")
            .OrderByDescending(e => e.Score).ThenBy(e => e.Event.Start).ThenBy(e => cards[e.Event].Id, StringComparer.Ordinal)
            .Select(e => cards[e.Event]).ToArray();
    }
}
