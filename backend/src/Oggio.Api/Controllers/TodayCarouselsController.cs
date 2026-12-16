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

// The family read of published rows (L2-140). It names no kind, admin or editorial detail.
[ApiController, Route("api/today/carousels")]
public sealed class TodayCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue, IMediator bus,
    IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog, IScores scores,
    IConfiguration config) : ControllerBase
{
    private const int Fewest = 3, Shown = 10, Rows = 15;

    [HttpGet]
    public async Task<TodayCarousels> Read(CancellationToken token)
    {
        var id = HttpContext.Require();
        // Today answers first, so a household that has not finished setup gets no events.
        var today = await bus.Send(new GetToday(id), token);
        if (!AdminServices.Configured(config)) return new([], 0);
        var live = await carousels.Live(today.Date, token);
        if (live.Length == 0 || today.Picks.Length == 0) return new([], 0);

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

        var rows = live.Where(item => item.Draft.Kind == "editorial")
            .Select(item => (item, chosen: item.Draft.EventIds.Where(eligible.ContainsKey).ToArray()))
            .Where(x => x.chosen.Length >= Fewest).Take(Rows).ToArray();
        return new([.. rows.Select(x => new TodayCarousel(x.item.Slug, x.item.Draft.Title, x.item.Draft.Note,
            x.item.Draft.Size, x.chosen.Length, [.. x.chosen.Take(Shown).Select(key =>
            {
                var (_, item, minutes) = eligible[key];
                return new CarouselCard(key, item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone),
                    minutes, mode, item.Price,
                    item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null,
                    item.Url, found.GetValueOrDefault(key)?.Number, item.Provider);
            })]))], rows.SelectMany(x => x.chosen).Distinct().Count());
    }
}
