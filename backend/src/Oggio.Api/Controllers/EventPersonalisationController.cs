using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api.Controllers;

/// <summary>L2-309, L2-311. Only the signed-in household may request this companion to a public event.</summary>
[ApiController, Route("api/personalisation/events")]
public sealed class EventPersonalisationController(IHouseholds homes, IListings listings, ShareEventIndex index,
    ITravel travel, Catalog catalog, TimeProvider clock, IScores scores) : ControllerBase
{
    public sealed record Card(string Id, string Title, string When, string Venue, string? Price, string? Image, string? Url);
    public sealed record View(Card Event, bool Hidden, Card[] Related);

    [HttpGet("{id}")]
    public async Task<ActionResult<View>> Read(string id, CancellationToken token)
    {
        Response.Headers.CacheControl = "private, no-store";
        if (AccountSession.Current(HttpContext) == null) return Unauthorized();
        var family = await homes.Require(HttpContext.Require(), token);
        var home = family.ReadyHome();
        var now = clock.GetUtcNow();
        if (id.Length != Verification.ShortId ||
            index.Find(await listings.Upcoming(token), id.ToLowerInvariant()) is not var (fullId, known) ||
            known.Item.End <= now) return NotFound();

        var seed = known.Item;
        var here = new Place(seed.Latitude, seed.Longitude, home.Zone);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        var walk = family.Answer("cars") == "None";
        var buffers = family.Plans.ToDictionary(plan => plan.Id, plan => travel.PlanBuffer(home, plan.Where, walk));
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var similar = (await listings.Read(token)).Where(item =>
            (item.Title, item.Venue) != (seed.Title, seed.Venue) && item.Start > now &&
            (seed.Category != null && seed.Category == item.Category || item.Interests.Intersect(seed.Interests).Any()) &&
            here.KilometresTo(item.Latitude, item.Longitude) <= Area.Kilometres).ToArray();
        var mixed = await scores.Mixed(similar, token);
        var candidates = similar.Select(item => new Candidate(item, travel.Minutes(home, item, walk)));
        var row = Ranking.ForCarousel(family, now, candidates, buffers, faith, sitter: false)
            .Where(x => !mixed.Contains(Verification.EventId(x.Event)) || x.MatchInterest != null || x.TodayPlanId != null)
            .DistinctBy(x => (x.Event.Title, x.Event.Venue)).Take(3).ToArray();

        Card Describe(Listing item) => new(Verification.EventId(item), item.Title,
            TimeZoneInfo.ConvertTime(item.Start, zone).ToString("ddd d MMM · h:mm tt", CultureInfo.InvariantCulture),
            item.Venue, item.Price switch { null => null, 0 => "Free", _ => FormattableString.Invariant($"${item.Price:0.##}") },
            item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null,
            Facts.PublicLink(item.Url) ? item.Url : null);
        return new View(Describe(seed), family.Personal.Hidden.Any(x => x.Id == fullId),
            row.Length < 3 ? [] : [.. row.Select(x => Describe(x.Event))]);
    }
}
