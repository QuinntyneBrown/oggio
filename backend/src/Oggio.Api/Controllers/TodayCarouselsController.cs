using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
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
    IConfiguration config) : ControllerBase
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

        // This weekend's events, each judged for its own day. An early look is not ready to browse.
        var ahead = eligible.Values
            .Where(x => !onToday.Contains(x.Id) && x.Confidence is "Likely" or "Verified" &&
                weekend.Contains(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(x.Event.Start, zone).DateTime)))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.Id).ToArray();
        var first = live.FirstOrDefault(item => item.Draft.Rule == "thisWeekend");
        var rows = live.Where(item => item.Draft.Kind == "editorial" || item == first)
            .Select(item => item == first
                ? new Row(WeekendSlug, item.Draft.Title, "", item.Draft.Size, true, ahead)
                : new Row(item.Slug, item.Draft.Title, item.Draft.Note, item.Draft.Size, false,
                    [.. item.Draft.EventIds.Where(onToday.Contains)]))
            .Where(x => x.Chosen.Length >= Fewest).ToArray();
        return (rows, today.Date, Card);
    }
}
