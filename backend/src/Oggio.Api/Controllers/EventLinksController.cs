using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>What is reached from an event's link: its document, calendar file, the sitemap and a household's fit.</summary>
[ApiController]
public sealed class EventLinksController(EventPages pages, IListings listings, EventDocument document, TimeProvider clock) : ControllerBase
{
    private void Shared(TimeSpan keep) =>
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = keep };

    private static EntityTagHeaderValue Tag(string value) => new('"' + value + '"', isWeak: true);

    /// <summary>The family app's document, naming the event for link previews and search (L2-299).</summary>
    [HttpGet("/e/{slug}"), HttpHead("/e/{slug}")]
    public async Task<IActionResult> Document(string slug, [FromServices] IMediator bus, CancellationToken token)
    {
        var page = EventAddress.Id(slug) is { } id ? await bus.Send(new GetEventPage(id), token) : null;
        var (html, tag) = document.For(page);
        Shared(TimeSpan.FromMinutes(1));
        if (page == null) Response.StatusCode = StatusCodes.Status404NotFound;
        return File(System.Text.Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", lastModified: null, entityTag: Tag(tag));
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap([FromServices] CollectionPages collections, [FromServices] ICollectionStore store, CancellationToken token)
    {
        Shared(TimeSpan.FromHours(1));
        return Content(document.Sitemap(await collections.Published(store, token), await pages.Upcoming(listings, token)), "application/xml; charset=utf-8");
    }

    [HttpGet("/robots.txt")]
    public IActionResult Robots()
    {
        Shared(TimeSpan.FromHours(1));
        return Content($"User-agent: *\nAllow: /\nDisallow: /api/\nSitemap: {document.Site}/sitemap.xml\n", "text/plain; charset=utf-8");
    }

    /// <summary>One event for a calendar app (L2-295). A finished event has none.</summary>
    [HttpGet("/api/events/{id}/calendar.ics")]
    public async Task<IActionResult> Calendar(string id, CancellationToken token)
    {
        if (EventAddress.Id(id) != id || await pages.Event(id, listings, token) is not { EndedAt: null } found) return NotFound();
        var item = found.Event.Item;
        var slug = EventAddress.Slug(item.Title, item.Venue, Verification.EventId(item));
        var bytes = System.Text.Encoding.UTF8.GetBytes(document.Calendar(item, id, slug, found.Event.CheckedAt));
        Shared(TimeSpan.FromMinutes(1));
        return File(bytes, "text/calendar; charset=utf-8", slug + ".ics", lastModified: null,
            entityTag: Tag(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..32]));
    }

    /// <summary>
    /// Why this event fits the household that asks, as Today would word it (L2-296). Never part of the public
    /// answer and never kept by a cache. 204 when the event does not fit or setup is not finished.
    /// </summary>
    [HttpGet("/api/events/{id}/fit")]
    public async Task<IActionResult> Fit(string id, [FromServices] IHouseholds homes, [FromServices] ITravel travel,
        [FromServices] Catalog catalog, CancellationToken token)
    {
        var household = HttpContext.Require();
        Response.Headers.CacheControl = "private, no-store";
        if (EventAddress.Id(id) != id || await pages.Event(id, listings, token) is not { } found) return NotFound();
        var family = await homes.Require(household, token);
        if (found.EndedAt != null || family.Home is not { } home || family.ResumeKey != null) return NoContent();
        var item = found.Event.Item;
        var walk = family.Answer("cars") == "None";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        var now = clock.GetUtcNow();
        var buffers = family.Plans.ToDictionary(plan => plan.Id, plan => travel.PlanBuffer(home, plan.Where, walk));
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.Start, zone).DateTime);
        var fits = Ranking.Eligible(family, date, now, [new Candidate(item, travel.Minutes(home, item, walk))], buffers, faith);
        if (fits.Length == 0) return NoContent();
        var pick = Ranking.Describe(family, fits)[0];
        return Ok(new { pick.Reason, pick.Minutes, Mode = pick.Travel == "walk" ? "walk" : "car" });
    }
}
