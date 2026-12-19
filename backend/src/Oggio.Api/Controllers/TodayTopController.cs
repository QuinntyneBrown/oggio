using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

public sealed record TodayTop(CarouselCard[] Events);

/// <summary>L2-416: the household's ten best events of today and the next six days, without today's picks.</summary>
[ApiController, Route("api/today/top")]
public sealed class TodayTopController(IMediator bus, IHouseholds homes, IListings listings, ITravel travel,
    TimeProvider clock, Catalog catalog, IScores scores, AdminCatalogue catalogue, IConfiguration config) : ControllerBase
{
    private const int Days = 7, Fewest = 3, Shown = 10;

    [HttpGet]
    public async Task<TodayTop> Read(CancellationToken token)
    {
        var id = HttpContext.Require();
        HttpContext.Response.Headers.CacheControl = "private, no-store";
        // Today answers first, so a household that has not finished setup gets no events.
        var today = await bus.Send(new GetToday(id), token);
        if (today.Picks.Length == 0) return new([]);

        var family = await homes.Require(id, token);
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var picked = today.Picks.Select(p => p.Id?.ToLowerInvariant()).ToHashSet();
        var days = Schedule.Options(family, await listings.Read(token), travel, clock.GetUtcNow(), Days, catalog,
            listings.IsMerged);
        // Each day's own exclusions already apply. Highest score first, ties by start, then the listing ID (criterion 1).
        var ranked = days.SelectMany(day => day.Eligible)
            .Select(x => (Id: Verification.EventId(x.Event), Outing: x))
            .Where(x => !picked.Contains(x.Id))
            .DistinctBy(x => x.Id)
            .OrderByDescending(x => x.Outing.Score).ThenBy(x => x.Outing.Event.Start)
            .ThenBy(x => x.Id, StringComparer.Ordinal)
            .Take(Shown).ToArray();
        if (ranked.Length < Fewest) return new([]);

        var found = await scores.Read(ranked.Select(x => x.Id), token);
        var covers = AdminServices.Configured(config);
        return new([.. ranked.Select(x => CarouselCards.Of(x.Id, x.Outing.Event, x.Outing.Minutes, mode, zone,
            found.GetValueOrDefault(x.Id)?.Number, covers ? CarouselCards.Cover(catalogue, x.Id) : null))]);
    }
}
