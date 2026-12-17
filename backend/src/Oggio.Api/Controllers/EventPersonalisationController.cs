using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api.Controllers;

/// <summary>L2-311: whether the household hid this event. Only the signed-in household may request this companion to a public event.</summary>
[ApiController, Route("api/personalisation/events")]
public sealed class EventPersonalisationController(IHouseholds homes, IListings listings, ShareEventIndex index,
    TimeProvider clock) : ControllerBase
{
    public sealed record Card(string Id, string Title, string When, string Venue, string? Price, string? Image, string? Url);
    public sealed record View(Card Event, bool Hidden);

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
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        Card Describe(Listing item) => new(Verification.EventId(item), item.Title,
            TimeZoneInfo.ConvertTime(item.Start, zone).ToString("ddd d MMM · h:mm tt", CultureInfo.InvariantCulture),
            item.Venue, item.Price switch { null => null, 0 => "Free", _ => FormattableString.Invariant($"${item.Price:0.##}") },
            item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null,
            Facts.PublicLink(item.Url) ? item.Url : null);
        return new View(Describe(seed), family.Personal.Hidden.Any(x => x.Id == fullId));
    }
}
