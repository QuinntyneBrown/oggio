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
    CarouselCard[] Events, DateOnly Date);

// The family read of published rows (L2-140). It names no kind, admin or editorial detail.
[ApiController, Route("api/today/carousels")]
public sealed class TodayCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue, IMediator bus,
    IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog, IScores scores,
    IConfiguration config) : ControllerBase
{
    private const int Fewest = 3, Shown = 10, Rows = 15, PageLimit = 200;

    [HttpGet]
    public async Task<TodayCarousels> Read(CancellationToken token)
    {
        var (rows, _, card) = await Qualifying(token);
        var shown = rows.Take(Rows).ToArray();
        return new([.. shown.Select(x => new TodayCarousel(x.Item.Slug, x.Item.Draft.Title, x.Item.Draft.Note,
            x.Item.Draft.Size, x.Chosen.Length, [.. x.Chosen.Take(Shown).Select(card)]))],
            shown.SelectMany(x => x.Chosen).Distinct().Count());
    }

    // One row's own page. A missing, paused, out of date or thin row is the same answer (L2-140).
    [HttpGet("{slug}")]
    public async Task<ActionResult<CarouselPageView>> One(string slug, CancellationToken token)
    {
        var (rows, date, card) = await Qualifying(token);
        var found = rows.FirstOrDefault(x => x.Item.Slug == slug);
        if (found.Item == null) return NotFound();
        var draft = found.Item.Draft;
        return new CarouselPageView(slug, draft.Title, draft.Note, draft.Size, found.Chosen.Length,
            [.. found.Chosen.Take(PageLimit).Select(card)], date);
    }

    private async Task<((AdminCarousels.StoredCarousel Item, string[] Chosen)[] Rows, DateOnly Date,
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
        var eligible = Schedule.Options(family, events, travel, clock.GetUtcNow(), 1, catalog, listings.IsMerged)
            .Single().Eligible
            .Select(x => (Id: Verification.EventId(x.Event), x.Event, x.Minutes))
            .Where(x => published.Contains(x.Id) && !picked.Contains(x.Id))
            .DistinctBy(x => x.Id).ToDictionary(x => x.Id);
        var found = await scores.Read(eligible.Keys, token);
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);

        CarouselCard Card(string key)
        {
            var (_, item, minutes) = eligible[key];
            return new(key, item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone), minutes, mode,
                item.Price, item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true
                    ? item.ImagePath : null,
                item.Url, found.GetValueOrDefault(key)?.Number, item.Provider);
        }

        var rows = live.Where(item => item.Draft.Kind == "editorial")
            .Select(item => (Item: item, Chosen: item.Draft.EventIds.Where(eligible.ContainsKey).ToArray()))
            .Where(x => x.Chosen.Length >= Fewest).ToArray();
        return (rows, today.Date, Card);
    }
}
