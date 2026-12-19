using MediatR;
using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure.Images;

namespace Oggio.Api.Controllers;

public sealed record CarouselCard(string Id, string Title, string Venue, DateTimeOffset Start, int? Minutes,
    string Mode, decimal? Price, string? ImagePath, string Url, int? Score, string? Provider,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Cost = null)
{
    // What Today's vibe chips filter by (L2-415). A catalogue-only event knows only whether it is free.
    public string[] Vibes { get; init; } = [];
}
public sealed record TodayCarousel(string Slug, string Title, string Note, string Size, int Count,
    CarouselCard[] Events,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CollectionSlug,
    // Only a carousel from tags or from a query holds films and restaurants, and only when it has some (L2-414 criterion 5).
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CarouselFilm[]? Films = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RestaurantCard[]? Restaurants = null);
public sealed record TodayCarousels(TodayCarousel[] Carousels, int Total,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Unfiltered);
public sealed record CarouselPageView(string Slug, string Title, string Note, string Size, int Count,
    CarouselCard[] Events, DateOnly Date, bool Weekend,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CollectionSlug,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Unfiltered,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CarouselFilm[]? Films = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RestaurantCard[]? Restaurants = null);

// The family read of published rows (L2-140). It names no kind, admin or editorial detail.
[ApiController, Route("api/today/carousels")]
public sealed class TodayCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue, IMediator bus,
    IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog, IScores scores,
    IConfiguration config, IRecommendationEngine engine, CarouselVisibility visibility,
    CollectionPages collections, CollectionSources sources, CarouselSources chosen) : ControllerBase
{
    private const int Fewest = 3, Shown = 10, Rows = 15, PageLimit = 200;
    private const string WeekendSlug = "this-weekend";

    private sealed record Row(string Slug, string Title, string Note, string Size, bool Weekend, string[] Chosen, string? CollectionSlug = null)
    {
        // A carousel from tags or from a query also holds these (L2-414).
        public Film[] Films { get; init; } = [];
        public CarouselSources.Place[] Places { get; init; } = [];
        public int Count => Chosen.Length + Films.Length + Places.Length;

        // The first of the combined order, an event, a film and a restaurant in turn (L2-414 criterion 4).
        public (string[] Events, CarouselFilm[]? Films, RestaurantCard[]? Restaurants) First(int limit)
        {
            var kept = CarouselSources.Take(new(Chosen, Films, Places), limit);
            return (kept.Events, kept.Films.Length == 0 ? null : [.. kept.Films.Select(CarouselFilm.From)],
                kept.Restaurants.Length == 0 ? null : [.. kept.Restaurants.Select(x => x.Card)]);
        }
    }

    [HttpGet]
    public async Task<TodayCarousels> Read(CancellationToken token)
    {
        var (rows, _, card) = await Qualifying(token);
        var shown = visibility.Filter ? rows.Take(Rows).ToArray() : rows;
        // Only the filtered heading excludes weekend events from its count (L2-246).
        TodayCarousel Carousel(Row x)
        {
            var (events, films, places) = x.First(Shown);
            return new(x.Slug, x.Title, x.Note, x.Size, x.Count, [.. events.Select(card)], x.CollectionSlug, films, places);
        }
        return new([.. shown.Select(Carousel)],
            shown.Where(x => !visibility.Filter || !x.Weekend).SelectMany(x => x.Chosen).Distinct().Count(), !visibility.Filter);
    }

    // The detail route uses the same visibility rules as the list (L2-368).
    [HttpGet("{slug}")]
    public async Task<ActionResult<CarouselPageView>> One(string slug, CancellationToken token)
    {
        var (rows, date, card) = await Qualifying(token);
        var found = rows.FirstOrDefault(x => x.Slug == slug);
        if (found == null) return NotFound();
        var (events, films, places) = found.First(visibility.Filter ? PageLimit : found.Count);
        return new CarouselPageView(slug, found.Title, found.Note, found.Size, found.Count,
            [.. events.Select(card)], date, found.Weekend, found.CollectionSlug, !visibility.Filter, films, places);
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
        if (live.Length == 0 || visibility.Filter && today.Picks.Length == 0) return ([], today.Date, None);

        var family = await homes.Require(id, token);
        var filter = visibility.Filter;
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var upcoming = await catalogue.Upcoming(token, includeUnderway: !filter);
        var published = upcoming.Select(e => e.Card.Id).ToHashSet();
        var events = await listings.Read(token);
        var weekend = WeekendWindow.Dates(today.Date);
        var nightOut = live.FirstOrDefault(item => item.Draft.Signal == "aNightOut");
        var when = nightOut == null ? null : Booked(family, today.Date);
        var picked = today.Picks.Select(p => p.Id?.ToLowerInvariant()).ToHashSet();
        var now = clock.GetUtcNow();
        // Source membership and ranking are independent of the optional household exclusions.
        RankedOuting[] candidates;
        IEnumerable<RankedOuting> pool;
        if (filter)
        {
            var reach = weekend.Length == 0 ? 1 : weekend[^1].DayNumber - today.Date.DayNumber + 1;
            var days = Schedule.Options(family, events, travel, now, reach, catalog, listings.IsMerged).ToArray();
            candidates = [.. days[0].Eligible];
            pool = days.SelectMany(day => day.Eligible);
        }
        else
        {
            var available = upcoming.Select(e => e.Listing).OfType<Listing>()
                .Select(e => new Candidate(e, travel.Minutes(family.ReadyHome(), e, mode == "walk")));
            candidates = [.. Ranking.ForCarousel(family, now, available, null, faith, sitter: false, includeAll: true)];
            pool = candidates;
        }
        var eligible = pool.Select(x => (Id: Verification.EventId(x.Event), x.Event, x.Minutes, x.Score, x.Confidence))
            .Where(x => !filter || published.Contains(x.Id) && !picked.Contains(x.Id))
            .DistinctBy(x => x.Id).ToDictionary(x => x.Id);
        var sourceIds = candidates.Select(x => Verification.EventId(x.Event)).Where(eligible.ContainsKey).ToHashSet();
        var evenings = when == null ? [] : EveningsForTwo(family, events, !filter)
            .Where(x => published.Contains(x.Id) && (!filter || !picked.Contains(x.Id))).DistinctBy(x => x.Id).ToArray();
        foreach (var x in evenings) eligible.TryAdd(x.Id, x);

        // The published catalogue can also include a concert with no feed listing or event page.
        var standalone = upcoming.Where(e => !filter && e.Listing == null).ToDictionary(e => e.Card.Id);
        var found = await scores.Read(eligible.Keys, token);
        DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, zone).DateTime;
        // The team's cover, at card size, from the event's public photo address (L2-137 criterion 3).
        // Admin addresses are private, so an event with no described photo keeps only a picture Oggio hosts.
        string? Cover(string key) => catalogue.Described(key).FirstOrDefault(image => Guid.TryParse(image.Id, out _)) is { } cover
            ? $"/api/events/{EventAddress.Short(key)}/photos/{cover.Id}?w={CardPicture.Width}" : null;
        CarouselCard Card(string key)
        {
            if (standalone.TryGetValue(key, out var entry))
            {
                // A catalogue-only event has no public page, so only a picture Oggio hosts can show.
                var card = entry.Card;
                return new(key, card.Title, card.Venue, TimeZoneInfo.ConvertTime(entry.Start, zone), null, mode,
                    null, EventPages.Hosted(card.Photo), "", card.Score, null, card.Cost)
                { Vibes = string.Equals(card.Cost, "Free", StringComparison.OrdinalIgnoreCase) ? ["free"] : [] };
            }
            var (_, item, minutes, _, _) = eligible[key];
            return new(key, item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone), minutes, mode,
                item.Price, Cover(key) ?? EventPages.Hosted(item.ImagePath),
                item.Url, found.GetValueOrDefault(key)?.Number, item.Provider) { Vibes = Oggio.Domain.Vibes.Of(item) };
        }

        var ranked = candidates.Where(x => sourceIds.Contains(Verification.EventId(x.Event)))
            .DistinctBy(x => Verification.EventId(x.Event))
            // Highest score first, and ties by the earlier start, then the lower listing ID (L2-141).
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start)
            .ThenBy(x => Verification.EventId(x.Event), StringComparer.Ordinal).ToArray();
        static string[] Ids(IEnumerable<RankedOuting> items) => [.. items.Select(x => Verification.EventId(x.Event))];

        string[] Automatic(string rule)
        {
            if (filter) return Ids(CarouselRules.Automatic(rule, ranked, now, zone,
                x => found.GetValueOrDefault(Verification.EventId(x.Event))?.Number));
            var options = upcoming.Select(e => new CarouselOption(e, Local(e.Start),
                e.Listing == null ? null : eligible[e.Card.Id].Minutes));
            return [.. CarouselOption.Automatic(options, rule, now).Select(card => card.Id)];
        }

        // This weekend's events, each judged for its own day. An early look is not ready to browse.
        var ahead = eligible.Values
            .Where(x => (!filter || !sourceIds.Contains(x.Id) && x.Confidence is "Likely" or "Verified") &&
                weekend.Contains(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(x.Event.Start, zone).DateTime)))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.Id)
            .Concat(standalone.Values.Where(x => weekend.Contains(DateOnly.FromDateTime(Local(x.Start))))
                .Select(x => x.Card.Id)).ToArray();
        var first = live.FirstOrDefault(item => item.Draft.Rule == "thisWeekend");
        var saved = live.FirstOrDefault(item => item.Draft.Signal == "somethingYouSaved");
        var similar = saved == null ? null : await Similar(family, events, published, Ids(ranked), token);

        var gathered = new Dictionary<Guid, (string[] Ids, string? Slug)>();
        foreach (var item in live.Where(item => item.Draft.Kind == "collections"))
        {
            var lists = await collections.Events(item.Draft.Collections!, sources, token, unlimited: !filter);
            gathered[item.Id] = ([.. CollectionMix.Combine([.. lists.Select(list => list.EventIds.Where(sourceIds.Contains).ToArray())],
                item.Draft.Combine!, filter ? item.Draft.Limit!.Value : int.MaxValue).Select(x => x.Id)], lists.FirstOrDefault()?.Slug);
        }

        // Events, films and restaurants that tags or a query choose (L2-414). Events are those the household could see.
        var sourced = new Dictionary<Guid, Row>();
        foreach (var item in live.Where(item => item.Draft.Sourced))
        {
            CarouselSources.Found hit;
            try
            {
                hit = await chosen.Read(item.Draft, (film, settings) => family.Personal.WantsFilms && !family.Personal.HidesFilm(film.Id) &&
                    (!filter || settings.Allows(film, family)), token);
            }
            // A stored query is checked when it is saved, so this is only a rule the language no longer reads.
            catch (RuleProblemException) { hit = CarouselSources.Found.None; }
            hit = hit with { Events = [.. hit.Events.Where(id => filter ? sourceIds.Contains(id) : eligible.ContainsKey(id) || standalone.ContainsKey(id))] };
            if (filter) hit = CarouselSources.Take(hit, item.Draft.Limit!.Value);
            sourced[item.Id] = new(item.Slug, item.Draft.Title, item.Draft.Note, item.Draft.Size, false, hit.Events)
            {
                Films = hit.Films, Places = hit.Restaurants
            };
        }

        // Each definition's rows, in the team's order. Nothing filled here is ever stored (L2-142).
        IEnumerable<Row> Fill(AdminCarousels.StoredCarousel item)
        {
            var draft = item.Draft;
            Row Make(string title, string note, string[] chosen, string? slug = null) =>
                new(slug ?? item.Slug, title, note, draft.Size, false, chosen);
            if (item == first || !filter && draft.Rule == "thisWeekend") return [new(item == first ? WeekendSlug : item.Slug, draft.Title, "", draft.Size, true, ahead)];
            if ((item == saved || !filter && draft.Signal == "somethingYouSaved") && similar is var (seed, alike))
                return [Make(CarouselTemplate.Fill(draft.Title, new Dictionary<string, string> { ["saved"] = seed }),
                    "", alike)];
            if ((item == nightOut || !filter && draft.Signal == "aNightOut") && when != null)
                return [Make(draft.Title,
                    CarouselTemplate.Fill(draft.Note, new Dictionary<string, string> { ["when"] = when }),
                    [.. evenings.Select(x => x.Id)])];
            IEnumerable<Row> filled = draft.Kind switch
            {
                "editorial" => [Make(draft.Title, draft.Note, [.. draft.EventIds.Where(id => sourceIds.Contains(id) || standalone.ContainsKey(id))])],
                "collections" => [Make(draft.Title, draft.Note, gathered[item.Id].Ids) with { CollectionSlug = gathered[item.Id].Slug }],
                // One with nothing to show is left out, whatever the visibility rules (L2-412 criterion 7).
                "tags" or "query" => sourced[item.Id].Count == 0 ? [] : [sourced[item.Id]],
                "automatic" when draft.Rule != "thisWeekend" => [Make(draft.Title, draft.Note, Automatic(draft.Rule!))],
                // A position names the row in an address, never the person or their interest.
                "personal" when draft.Signal is not ("somethingYouSaved" or "aNightOut") =>
                    PersonalCarousels.Expand(draft.Signal!, draft.Title, draft.Note, family, ranked, faith, filter)
                        .Select(x => Make(x.Title, x.Note, Ids(x.Events),
                            x.Position is { } position ? $"{item.Slug}--{position}" : null)),
                _ => []
            };
            // A template without a matching signal must not expose raw placeholders.
            return filter || draft.Sourced ? filled : filled.DefaultIfEmpty(Make(draft.Title.Contains('{') ? "For your family" : draft.Title, "", []));
        }

        var rows = live.SelectMany(Fill).Where(x => !filter || x.Count >= Fewest).ToArray();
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
            var alike = (await engine.Recommend(key, filter, visibility.Filter ? PageLimit : Math.Max(1, ranked.Length), token))
                .Where(x => x.Alike && x.Event.Id != key).Select(x => x.Event.Id).ToHashSet();
            var similar = ranked.Where(alike.Contains).ToArray();
            if (similar.Length >= (visibility.Filter ? Fewest : 1)) return (seed.Title, similar);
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
        Household family, Listing[] events, bool includeAll)
    {
        var home = family.ReadyHome();
        var walk = family.Answer("cars") == "None";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        var buffers = family.Plans.ToDictionary(p => p.Id, p => travel.PlanBuffer(home, p.Where, walk));
        var nearby = events
            .Where(e => e.MinAge >= 16 && TimeZoneInfo.ConvertTime(e.Start, zone).Hour >= 17)
            .Select(e => new Candidate(e, travel.Minutes(home, e, walk)))
            .Where(x => includeAll || x.Minutes <= family.TravelLimit());
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        return (includeAll ? Ranking.ForCarousel(family, clock.GetUtcNow(), nearby, null, faith, true, true)
            : Ranking.Eligible(family, date, clock.GetUtcNow(), nearby, buffers, faith, childrenStayHome: true))
            .Select(x => (Id: Verification.EventId(x.Event), x.Event, x.Minutes, x.Score, x.Confidence))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start).ThenBy(x => x.Id, StringComparer.Ordinal);
    }
}
