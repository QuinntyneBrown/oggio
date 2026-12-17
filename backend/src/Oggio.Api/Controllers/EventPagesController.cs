using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api.Controllers;

[ApiController, Route("api/event-pages")]
public sealed class EventPagesController(IListings listings, FamilyDb db, Catalog catalog, AdminCatalogue catalogue,
    ShareEvents shares, IScores scores, TimeProvider clock, IWebHostEnvironment env) : ControllerBase
{
    private static readonly ShareEventIndex Index = new();
    private async Task<KnownEvent[]> Pages(CancellationToken token)
    {
        var inventory = await listings.ReadInventory(token);
        return inventory.Pages?.Value ?? await listings.Upcoming(token);
    }

    private async Task<KnownEvent?> Find(string slug, CancellationToken token)
    {
        var id = slug[(slug.LastIndexOf('-') + 1)..].ToLowerInvariant();
        var match = Index.Find(await Pages(token), id);
        return match is { } m && EventPage.Visible(m.Event.Item, clock.GetUtcNow()) ? m.Event : null;
    }

    private record Photo(string Src, string Alt);
    private record Link(string Slug, string Title, string When, string Venue);
    private record Page(string Slug, string Id, string Title, string When, string Venue, string? Area,
        string? Category, string? Url, decimal? Price, string? Ages, DateTimeOffset? Start, DateTimeOffset? End,
        DateTimeOffset? CheckedAt, string? Status, int? Score, Dictionary<string,string> Details,
        Photo[] Photos, Link[] Dates, Link[] Nearby, string Kind = "event");

    private async Task<Page?> Read(string slug, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        if (slug.StartsWith("film-") && int.TryParse(slug[5..], out var number))
        {
            if (await ListedFilms.Find(listings, number, now, token) is not var (film, over) ||
                DateOnly.FromDateTime(now.UtcDateTime) >= film.Release.AddDays(21).AddMonths(1)) return null;
            return new($"film-{number}", slug[5..], film.Title, $"In theatres from {film.Release:MMM d, yyyy}",
                "Theatres near you", null, film.Genres, null, null, film.Certificate, null, null, null,
                over ? "finished" : null, null, new() { ["about"] = film.Overview }, [], [], [], "film");
        }
        if (await Find(slug, token) is not { } known) return null;
        var item = known.Item;
        var id = Verification.EventId(item);
        var rows = await db.EventDetails.AsNoTracking().Where(x => x.EventId == id).ToListAsync(token);
        var details = EventFields.Fields(rows);
        await catalogue.Load(token);
        var edit = catalogue.Edited(id);
        var photos = edit?.Images.Where(i => i.Alt.Length > 0).OrderByDescending(i => i.Id == edit.CoverId)
            .Select(i => new Photo($"/images/events/{id}/{i.Id}.jpg", i.Alt)).ToList() ?? [];
        if (item.ImagePath is {} path && Regex.IsMatch(path, @"\A/images/(?:[\w-]+/)*[\w-]+\.(jpg|jpeg|png|webp)\z", RegexOptions.IgnoreCase))
            photos.Add(new(path, item.Title));
        var area = catalog.Places.MinBy(p => p.Value.KilometresTo(item.Latitude, item.Longitude));
        var here = new Place(item.Latitude, item.Longitude, area.Value.Zone);
        var others = (await listings.Upcoming(token)).Select(x => x.Item).Where(x => x.Start > now && Verification.Key(x) != Verification.Key(item));
        Link Card(Listing x) => new(EventPage.Slug(x), x.Title, shares.When(x), x.Venue);
        var dates = others.Where(x => x.Title == item.Title && x.Venue == item.Venue).OrderBy(x => x.Start).Take(6).Select(Card);
        var nearby = others.Where(x => x.Title != item.Title && (item.Category != null && x.Category == item.Category ||
            x.Interests.Intersect(item.Interests).Any()) && here.KilometresTo(x.Latitude,x.Longitude) <= 25)
            .OrderBy(x => x.Start).DistinctBy(x => x.Title).Take(3).Select(Card);
        var ages = item.BirthToMonths is int months ? $"Birth to {months} months" :
            item.MinAge > 0 || item.MaxAge is > 0 and < 99 ? $"{item.MinAge}–{item.MaxAge} years" : null;
        return new(EventPage.Slug(item), id, item.Title, shares.When(item), item.Venue, area.Key, item.Category,
            Facts.PublicLink(item.Url) ? item.Url : null, item.Price, ages, item.Start, item.UnknownEnd ? null : item.End,
            known.CheckedAt, item.End <= now ? "finished" : details.GetValueOrDefault("status"),
            (await scores.Read([id], token)).GetValueOrDefault(id)?.Number, details, [.. photos], [.. dates], [.. nearby]);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken token) =>
        await Read(slug, token) is {} page ? Ok(page) : NotFound();

    [HttpGet("/images/events/{id}/{photo:guid}.jpg")]
    public async Task<IActionResult> Image(string id, Guid photo, CancellationToken token)
    {
        if (await Find(id, token) == null) return NotFound();
        await catalogue.Load(token);
        if (catalogue.Edited(id)?.Images.Any(x => x.Id == photo.ToString("N") && x.Alt.Length > 0) != true)
            return NotFound();
        var image = await catalogue.Photo(photo, false, token);
        return image == null ? NotFound() : File(image.Bytes, image.ContentType);
    }

    [HttpGet("{slug}/sender")]
    public IActionResult Sender(string slug, [FromQuery] string token,
        [FromServices] Microsoft.AspNetCore.DataProtection.IDataProtectionProvider provider)
    {
        Response.Headers.CacheControl = "private, no-store";
        var name = EventSender.Read(provider, "https://oggio.ca/e/" + slug, token);
        return name == null ? NoContent() : Ok(new { name });
    }

    [HttpGet("{slug}/member")]
    public async Task<IActionResult> Member(string slug, [FromServices] IHouseholds homes,
        [FromServices] ITravel travel, [FromServices] ShareSettings settings, CancellationToken token)
    {
        Response.Headers.CacheControl = "private, no-store";
        if (AccountSession.Current(HttpContext) == null || BrowserSession.Current(HttpContext) is not {} id ||
            await homes.Find(id, token) is not { Home: {} home } family) return NoContent();
        var item = (await Find(slug, token))?.Item;
        var walk = family.Answer("cars") == "None";
        return Ok(new { settings.Available, mode = walk ? "walk" : "drive",
            minutes = item == null ? (int?)null : travel.Minutes(home, item, walk),
            interests = item?.Interests.Intersect(family.Answers.Values.SelectMany(x => x)).ToArray() });
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken token)
    {
        var urls = (await Pages(token)).Where(x => EventPage.Visible(x.Item, clock.GetUtcNow()))
            .Select(x => "e/" + EventPage.Slug(x.Item)).Prepend("explore").Prepend("");
        return Content("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">" +
            string.Concat(urls.Select(x => $"<url><loc>https://oggio.ca/{x}</loc></url>")) + "</urlset>", "application/xml");
    }

    [HttpGet("/e/{slug}")]
    public async Task<IActionResult> Shell(string slug, CancellationToken token)
    {
        var page = await Read(slug, token);
        var file = env.WebRootFileProvider.GetFileInfo("index.html");
        var html = "<html><head></head><body></body></html>";
        if (file.Exists)
        {
            using var reader = new StreamReader(file.CreateReadStream());
            html = await reader.ReadToEndAsync(token);
        }
        html = Regex.Replace(html, """<title>.*?</title>|<(?:link rel="canonical"|meta\s+(?:name="(?:description|twitter:[^"]+)"|property="og:[^"]+"))[^>]*>""", "", RegexOptions.Singleline);
        var title = WebUtility.HtmlEncode(page?.Title ?? "We can't find that event");
        var desc = WebUtility.HtmlEncode(page?.Details.GetValueOrDefault("summary") ?? $"{page?.When} · {page?.Venue}");
        var url = "https://oggio.ca/e/" + page?.Slug;
        var image = "https://oggio.ca" + (page?.Photos.FirstOrDefault()?.Src ?? "/og-image.png");
        var tags = $"<title>{title} | Oggio</title>";
        if (page == null)
        {
            Response.StatusCode = 404;
            Response.Headers["X-Robots-Tag"] = "noindex";
        }
        else tags += $"""
            <link rel="canonical" href="{url}"><meta name="description" content="{desc}">
            <meta property="og:title" content="{title}"><meta property="og:description" content="{desc}">
            <meta property="og:url" content="{url}"><meta property="og:image" content="{image}">
            <meta name="twitter:card" content="summary_large_image">
            """;
        Response.Headers.CacheControl = "public, max-age=0, must-revalidate";
        var head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        return Content(head < 0 ? $"<head>{tags}</head>{html}" : html.Insert(head, tags), "text/html");
    }
}

