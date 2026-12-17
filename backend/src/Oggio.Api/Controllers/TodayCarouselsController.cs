using MediatR;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

public sealed record CarouselCard(string Id, string Title, string Venue, DateTimeOffset Start, int Minutes,
    string Mode, decimal? Price, string? ImagePath, string Url, int? Score, string? Provider);
public sealed record TodayCarousel(string Slug, string Title, string Note, string Size, int Count,
    CarouselCard[] Events);
public sealed record TodayCarousels(TodayCarousel[] Carousels, int Total);
public sealed record CarouselPageView(string Slug, string Title, string Note, string Size, int Count,
    CarouselCard[] Events, DateOnly Date, bool Weekend);

// The family read of published rows (L2-140). It names no kind, admin or editorial detail.
[ApiController, Route("api/today/carousels")]
public sealed class TodayCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue, IMediator bus,
    IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog, IScores scores,
    IConfiguration config, IRecommendationEngine engine,
    CollectionPages collections, CollectionSources sources) : ControllerBase
{
    private const int Fewest = 3, Shown = 10, Rows = 15, PageLimit = 200;
    private const string WeekendSlug = "this-weekend";

    private sealed record Row(string Slug, string Title, string Note, string Size, bool Weekend, string[] Chosen);

    [HttpGet]
    public async Task<TodayCarousels> Read(CancellationToken token)
    {
        var (rows, _, card) = await Qualifying(token);
        var shown = rows.Take(Rows).ToArray();
        // The line under the heading counts today's events only (L2-246).
        return new([.. shown.Select(x => new TodayCarousel(x.Slug, x.Title, x.Note, x.Size, x.Chosen.Length,
            [.. x.Chosen.Take(Shown).Select(card)]))],
            shown.Where(x => !x.Weekend).SelectMany(x => x.Chosen).Distinct().Count());
    }

    // One row's own page. A missing, paused, out of date or thin row is the same answer (L2-140).
    [HttpGet("{slug}")]
    public async Task<ActionResult<CarouselPageView>> One(string slug, CancellationToken token)
    {
        var (rows, date, card) = await Qualifying(token);
        var found = rows.FirstOrDefault(x => x.Slug == slug);
        if (found == null) return NotFound();
        return new CarouselPageView(slug, found.Title, found.Note, found.Size, found.Chosen.Length,
            [.. found.Chosen.Take(PageLimit).Select(card)], date, found.Weekend);
    }

    private async Task<(Row[] Rows, DateOnly Date,
        Func<string, CarouselCard> Card)> Qualifying(CancellationToken token)
    {
        var id = HttpContext.Require();
        // Personal titles and notes are the household's own (L2-142).
        HttpContext.Response.Headers.CacheControl = "private, no-store";
        // Today answers first, so a household that has not finished setup gets no events.
        var today = await bus.Send(new GetToday(id), token);
        CarouselCard None(string key) => throw new KeyNotFoundException(key);
        if (!AdminServices.Configured(config)) return ([], today.Date, None);
        var live = await carousels.Live(today.Date, token);
        if (live.Length == 0 || today.Picks.Length == 0) return ([], today.Date, None);

        var family = await homes.Require(id, token);
        var published = (await catalogue.Upcoming(token)).Select(e => e.Card.Id).ToHashSet();
        var events = await listings.Read(token);
        var picked = today.Picks.Select(p => p.Id?.ToLowerInvariant()).ToHashSet();
        var weekend = WeekendWindow.Dates(today.Date);
        var reach = weekend.Length == 0 ? 1 : weekend[^1].DayNumber - today.Date.DayNumber + 1;
        var days = Schedule.Options(family, events, travel, clock.GetUtcNow(), reach, catalog, listings.IsMerged)
            .ToArray();
        var eligible = days.SelectMany(day => day.Eligible)
            .Select(x => (Id: Verification.EventId(x.Event), x.Event, x.Minutes, x.Score, x.Confidence))
            .Where(x => published.Contains(x.Id) && !picked.Contains(x.Id))
            .DistinctBy(x => x.Id).ToDictionary(x => x.Id);
        var onToday = days[0].Eligible.Select(x => Verification.EventId(x.Event)).Where(eligible.ContainsKey)
            .ToHashSet();
        // Adults' evenings are judged apart, because the children stay home (L2-245).
        var nightOut = live.FirstOrDefault(item => item.Draft.Signal == "aNightOut");
        var when = nightOut == null ? null : Booked(family, today.Date);
        var evenings = when == null ? [] : EveningsForTwo(family, events)
            .Where(x => published.Contains(x.Id) && !picked.Contains(x.Id)).DistinctBy(x => x.Id).ToArray();
        foreach (var x in evenings) eligible.TryAdd(x.Id, x);

        var found = await scores.Read(eligible.Keys, token);
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);

        CarouselCard Card(string key)
        {
            var (_, item, minutes, _, _) = eligible[key];
            return new(key, item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone), minutes, mode,
                item.Price, item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true
                    ? item.ImagePath : null,
                item.Url, found.GetValueOrDefault(key)?.Number, item.Provider);
        }

        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var ranked = days[0].Eligible.Where(x => onToday.Contains(Verification.EventId(x.Event)))
            .DistinctBy(x => Verification.EventId(x.Event))
            // Highest score first, and ties by the earlier start, then the lower listing ID (L2-141).
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start)
            .ThenBy(x => Verification.EventId(x.Event), StringComparer.Ordinal).ToArray();
        static string[] Ids(IEnumerable<RankedOuting> items) => [.. items.Select(x => Verification.EventId(x.Event))];

        // This weekend's events, each judged for its own day. An early look is not ready to browse.
        var ahead = eligible.Values
            .Where(x => !onToday.Contains(x.Id) && x.Confidence is "Likely" or "Verified" &&
                weekend.Contains(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(x.Event.Start, zone).DateTime)))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.Id).ToArray();
        var first = live.FirstOrDefault(item => item.Draft.Rule == "thisWeekend");
        var saved = live.FirstOrDefault(item => item.Draft.Signal == "somethingYouSaved");
        var similar = saved == null ? null : await Similar(family, events, published, Ids(ranked), token);

        var gathered = new Dictionary<Guid, string[]>();
        foreach (var item in live.Where(item => item.Draft.Kind == "collections"))
        {
            var lists = await collections.Events(item.Draft.Collections!, sources, token);
            gathered[item.Id] = [.. CollectionMix.Combine([.. lists.Select(list => list.EventIds.Where(onToday.Contains).ToArray())],
                item.Draft.Combine!, item.Draft.Limit!.Value).Select(x => x.Id)];
        }

        // Each definition's rows, in the team's order. Nothing filled here is ever stored (L2-142).
        IEnumerable<Row> Fill(AdminCarousels.StoredCarousel item)
        {
            var draft = item.Draft;
            Row Make(string title, string note, string[] chosen, string? slug = null) =>
                new(slug ?? item.Slug, title, note, draft.Size, false, chosen);
            if (item == first) return [new(WeekendSlug, draft.Title, "", draft.Size, true, ahead)];
            if (item == saved && similar is var (seed, alike))
                return [Make(CarouselTemplate.Fill(draft.Title, new Dictionary<string, string> { ["saved"] = seed }),
                    "", alike)];
            if (item == nightOut && when != null)
                return [Make(draft.Title,
                    CarouselTemplate.Fill(draft.Note, new Dictionary<string, string> { ["when"] = when }),
                    [.. evenings.Select(x => x.Id)])];
            return draft.Kind switch
            {
                "editorial" => [Make(draft.Title, draft.Note, [.. draft.EventIds.Where(onToday.Contains)])],
                "collections" => [Make(draft.Title, draft.Note, gathered[item.Id])],
                "automatic" when draft.Rule != "thisWeekend" => [Make(draft.Title, draft.Note,
                    Ids(CarouselRules.Automatic(draft.Rule!, ranked, clock.GetUtcNow(), zone,
                        x => found.GetValueOrDefault(Verification.EventId(x.Event))?.Number)))],
                // A position names the row in an address, never the person or their interest.
                "personal" when draft.Signal is not ("somethingYouSaved" or "aNightOut") =>
                    PersonalCarousels.Expand(draft.Signal!, draft.Title, draft.Note, family, ranked, faith)
                        .Select(x => Make(x.Title, x.Note, Ids(x.Events),
                            x.Position is { } position ? $"{item.Slug}--{position}" : null)),
                _ => []
            };
        }

        var rows = live.SelectMany(Fill).Where(x => x.Chosen.Length >= Fewest).ToArray();
        return (rows, today.Date, Card);
    }

    // The newest of five saves that still lists and has enough events like it. The engine decides what is alike, and
    // only today's qualifying events may be in the row, in today's order (L2-244).
    private async Task<(string Title, string[] Similar)?> Similar(Household family, Listing[] events,
        HashSet<string> published, string[] ranked, CancellationToken token)
    {
        var allowed = ranked.ToHashSet();
        var filter = new RecommendationFilter(Fits: found => found.Where(x => allowed.Contains(x.Id)));
        var now = clock.GetUtcNow();
        foreach (var save in family.Saved.OrderByDescending(x => x.SavedAt).Take(5))
        {
            // Saves keep the pick's identifier, which is the catalogue's in capitals.
            var key = save.ListingId.ToLowerInvariant();
            var seed = events.FirstOrDefault(e => Verification.EventId(e) == key);
            if (seed == null || seed.End <= now || seed.Start > now && !published.Contains(key)) continue;
            var alike = (await engine.Recommend(key, filter, PageLimit, token))
                .Where(x => x.Alike && x.Event.Id != key).Select(x => x.Event.Id).ToHashSet();
            var similar = ranked.Where(alike.Contains).ToArray();
            if (similar.Length >= Fewest) return (seed.Title, similar);
        }
        return null;
    }

    // How long ago the household last had a sitter, for a household with a partner and a child.
    private static string? Booked(Household family, DateOnly today)
    {
        if (!family.Answers.ContainsKey("partner-name") || !family.Answers.Keys.Any(key =>
                key.StartsWith("child", StringComparison.Ordinal) && key.EndsWith("-age", StringComparison.Ordinal)))
            return null;
        var last = family.SitterBookings.Select(x => x.Date)
            .Where(date => date < today && today.DayNumber - date.DayNumber <= 14)
            .Order().Cast<DateOnly?>().LastOrDefault();
        return last is not { } day ? null : day == today.AddDays(-1) ? "yesterday"
            : "last " + day.ToString("dddd", CultureInfo.InvariantCulture);
    }

    // Adults' events from 17:00, checked without the two rules about children, who stay home.
    private IEnumerable<(string Id, Listing Event, int Minutes, double Score, string Confidence)> EveningsForTwo(
        Household family, Listing[] events)
    {
        var home = family.ReadyHome();
        var walk = family.Answer("cars") == "None";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        var buffers = family.Plans.ToDictionary(p => p.Id, p => travel.PlanBuffer(home, p.Where, walk));
        var nearby = events
            .Where(e => e.MinAge >= 16 && TimeZoneInfo.ConvertTime(e.Start, zone).Hour >= 17)
            .Select(e => new Candidate(e, travel.Minutes(home, e, walk)))
            .Where(x => x.Minutes <= family.TravelLimit());
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        return Ranking.Eligible(family, date, clock.GetUtcNow(), nearby, buffers, faith, childrenStayHome: true)
            .Select(x => (Id: Verification.EventId(x.Event), x.Event, x.Minutes, x.Score, x.Confidence))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start).ThenBy(x => x.Id, StringComparer.Ordinal);
    }
}
