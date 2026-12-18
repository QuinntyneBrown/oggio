using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Oggio.Api.Controllers;

/// <summary>L2-375: published restaurants for anyone, with or without a household.</summary>
[ApiController, Route("api/restaurants")]
public sealed class RestaurantsController(PublicRestaurants restaurants, IConfiguration settings) : ControllerBase
{
    private IActionResult Html((string Html, string Tag) document, TimeSpan keep, int status = StatusCodes.Status200OK)
    {
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = keep };
        Response.StatusCode = status;
        return File(System.Text.Encoding.UTF8.GetBytes(document.Html), "text/html; charset=utf-8", lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + document.Tag + '"', isWeak: true));
    }

    /// <summary>L2-385 criterion 5: the Places to eat page names itself for link previews and search.</summary>
    [HttpGet("/restaurants"), HttpHead("/restaurants")]
    public IActionResult ListDocument([FromServices] AppShell shell) =>
        Html(shell.Write(new("Places to eat · Oggio", "Family-friendly places to eat around the GTA, with hours, family details and how to book.",
            shell.Site + "/restaurants", shell.Site + "/og-image.png", "Oggio — events in the GTA, picked for your family")), TimeSpan.FromMinutes(1));

    /// <summary>
    /// L2-386 criteria 3 and 4: a restaurant's page names itself with its cover and name; an unknown, draft or closed one is a 404.
    /// An old address answers like the current one.
    /// </summary>
    [HttpGet("/r/{slug}"), HttpHead("/r/{slug}")]
    public async Task<IActionResult> Document(string slug, [FromServices] AppShell shell, CancellationToken token)
    {
        var page = await restaurants.One(slug, token);
        if (page is null)
        {
            Response.Headers.CacheControl = "no-cache";
            return Html(shell.Missing(), TimeSpan.Zero, StatusCodes.Status404NotFound);
        }
        var cover = page.Photos.FirstOrDefault();
        var (image, alt) = cover is null ? (shell.Site + "/og-image.png", "Oggio — events in the GTA, picked for your family") : (shell.Site + cover.Src, cover.Alt);
        var description = string.IsNullOrWhiteSpace(page.Summary) ? $"{page.Cuisine} · {page.Area}" : page.Summary;
        return Html(shell.Write(new(page.Name + " · Oggio", description, $"{shell.Site}/r/{page.Slug}", image, alt)), TimeSpan.FromMinutes(1));
    }

    [HttpGet("/api/restaurants")]
    public async Task<object> List(string? area, string? cuisine, int? price, bool openNow, CancellationToken token) =>
        new { restaurants = await restaurants.List(area, cuisine, price, openNow, token) };

    /// <summary>
    /// L2-389: the small selection feeds show. Off until <c>Restaurants:Feed:Count</c> is above 0, and then at most six.
    /// </summary>
    [HttpGet("feed")]
    public async Task<object> Feed(string? area, CancellationToken token)
    {
        var count = Math.Clamp(settings.GetValue<int?>("Restaurants:Feed:Count") ?? 0, 0, PublicRestaurants.MostInFeeds);
        Response.Headers.CacheControl = "public, max-age=300";
        return new { enabled = count > 0, restaurants = await restaurants.Feed(area, count, token) };
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<RestaurantPage>> One(string slug, CancellationToken token) =>
        await restaurants.One(slug, token) is { } page ? page : NotFound();

    [HttpGet("{slug}/photos/{photoId:guid}")]
    public async Task<IActionResult> Photo(string slug, Guid photoId, CancellationToken token)
    {
        var photo = await restaurants.Photo(slug, photoId, token);
        if (photo is null) return NotFound();
        Response.Headers.CacheControl = "public, max-age=3600";
        return File(photo.Bytes, photo.ContentType);
    }
}
