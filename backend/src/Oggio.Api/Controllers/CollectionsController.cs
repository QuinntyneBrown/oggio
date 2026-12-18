using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Collections;
using Oggio.Infrastructure.Images;

namespace Oggio.Api.Controllers;

/// <summary>Published collections for anyone: the facts, the document a link opens and the hero's crops.</summary>
[ApiController]
public sealed class CollectionsController(IMediator bus) : ControllerBase
{
    private void Shared(TimeSpan keep) =>
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = keep };

    private static EntityTagHeaderValue Tag(string value) => new('"' + value + '"', isWeak: true);

    // Kept for a minute only, so a collection that returns to an old slug never leaves a browser in a loop.
    private RedirectResult Moved(string address)
    {
        Shared(TimeSpan.FromMinutes(1));
        return RedirectPermanent(address + Request.QueryString);
    }

    /// <summary>Every published collection for the Collections page (L2-384): public facts, no draft, no account.</summary>
    [HttpGet("/api/collections")]
    public async Task<IActionResult> All([FromServices] Oggio.Infrastructure.FamilyDb db, [FromServices] CollectionPages pages, [FromServices] ICollectionStore store,
        [FromServices] Oggio.Api.Email.CollectionSignups signups, [FromServices] Oggio.Api.Email.CollectionMail mail, [FromServices] TimeProvider clock, CancellationToken token)
    {
        var listed = await bus.Send(new ListCollections(), token);
        // The one the team chose leads; the rest keep their order (L2-384 criterion 2).
        var featured = await Oggio.Api.FeaturedCollection.Slug(db, token);
        var order = await Oggio.Api.FeaturedCollection.Order(db, token);
        int Place(string slug) => Array.IndexOf(order, slug) is var at and >= 0 ? at : int.MaxValue;
        var tiles = listed.OrderByDescending(tile => tile.Slug == featured && featured is not null).ThenBy(tile => Place(tile.Slug)).ToArray();
        // A restaurant counts only while families can see it.
        var shown = tiles.Any(tile => tile.RestaurantIds.Length > 0)
            ? (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                db.Restaurants.Where(x => x.Status == Oggio.Domain.RestaurantRules.Published).Select(x => x.Id), token)).Select(x => x.ToString("N")).ToHashSet()
            : [];
        // How many follow a collection is told only while its email updates are on and can go out, and it has any (L2-384 criterion 3).
        var followers = new Dictionary<string, int>();
        if (mail.Ready)
        {
            var counts = await signups.Count(clock.GetUtcNow(), token);
            foreach (var live in await pages.Live(store, token))
                if (live.Emails.On && counts.TryGetValue(live.Id, out var count) && count.All > 0) followers[live.Slug] = count.All;
        }
        Shared(TimeSpan.FromMinutes(1));
        return Ok(new
        {
            collections = tiles.Select(tile => new
            {
                tile.Slug, tile.Name, tile.Tagline, tile.Hero, tile.Events, Restaurants = tile.RestaurantIds.Count(shown.Contains), tile.UpdatedOn,
                Following = followers.GetValueOrDefault(tile.Slug)
            })
        });
    }

    [HttpGet("/api/collections/{slug}")]
    public async Task<IActionResult> One(string slug, CancellationToken token)
    {
        var answer = await bus.Send(new GetCollection(slug), token);
        if (answer.MovedTo is { } current) return Moved("/api/collections/" + current);
        if (answer.File is not { } file) return NotFound();
        Shared(TimeSpan.FromMinutes(1));
        return File(file.Bytes, "application/json", fileDownloadName: null, lastModified: null, entityTag: Tag(file.Tag));
    }

    /// <summary>L2-383: the published restaurants a published collection holds, in its order. Nothing about a draft is sent.</summary>
    [HttpGet("/api/collections/{slug}/restaurants")]
    public async Task<IActionResult> Restaurants(string slug, [FromServices] CollectionPages pages, [FromServices] ICollectionStore store,
        [FromServices] PublicRestaurants restaurants, CancellationToken token)
    {
        if (await pages.Live(slug, store, token) is not { } live) return NotFound();
        Shared(TimeSpan.FromMinutes(1));
        return Ok(new { restaurants = await restaurants.ByIds(live.RestaurantIds, token) });
    }

    /// <summary>The Collections page's own document: a title, a description and the site's picture for link previews and search (L2-384).</summary>
    [HttpGet("/collections"), HttpHead("/collections")]
    public IActionResult Landing([FromServices] AppShell shell)
    {
        var (html, tag) = shell.Write(new("Collections · Oggio", "Themed sets of things to do and places to eat around the GTA, kept up to date by the Oggio team.",
            shell.Site + "/collections", shell.Site + "/og-image.png", "Oggio — events in the GTA, picked for your family"));
        Shared(TimeSpan.FromMinutes(1));
        return File(System.Text.Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", lastModified: null, entityTag: Tag(tag));
    }

    /// <summary>The family app's document, naming the collection for link previews and search (L2-334).</summary>
    [HttpGet("/c/{slug}"), HttpHead("/c/{slug}")]
    public async Task<IActionResult> Document(string slug, [FromServices] AppShell shell, CancellationToken token)
    {
        var answer = await bus.Send(new GetCollection(slug), token);
        if (answer.MovedTo is { } current) return Moved("/c/" + current);
        var (html, tag) = answer.File?.View is { } view
            ? shell.Write(new(view.Name + " · Oggio", view.Tagline, $"{shell.Site}/c/{view.Slug}", shell.Site + view.Share!.Photo, view.Hero!.Alt))
            : shell.Missing();
        if (answer.File != null) Shared(TimeSpan.FromMinutes(1));
        else
        {
            // Published a moment later, it shows at once.
            Response.Headers.CacheControl = "no-cache";
            Response.StatusCode = StatusCodes.Status404NotFound;
        }
        return File(System.Text.Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", lastModified: null, entityTag: Tag(tag));
    }

    /// <summary>A crop of a published collection's hero (L2-327 criterion 8). A photo never changes under its ID.</summary>
    [HttpGet("/images/collections/{photo:guid}/{focus}/{size}.jpg"), HttpHead("/images/collections/{photo:guid}/{focus}/{size}.jpg")]
    public async Task<IActionResult> Hero(Guid photo, string focus, string size, [FromServices] CollectionPages pages,
        [FromServices] ICollectionStore store, [FromServices] IMemoryCache cache, CancellationToken token)
    {
        if (!HeroCrop.Known(focus, size) || !await pages.Uses(photo.ToString("N"), store, token)) return NotFound();
        var key = (nameof(HeroCrop), photo, focus, size);
        if (!cache.TryGetValue(key, out byte[]? crop))
        {
            await PhotoEncoder.Decoder.WaitAsync(token);
            try
            {
                if (!cache.TryGetValue(key, out crop))
                {
                    if (await store.Photo(photo, token) is not { } bytes) return NotFound();
                    crop = HeroCrop.Render(bytes, focus, size);
                    cache.Set(key, crop, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(30) });
                }
            }
            finally { PhotoEncoder.Decoder.Release(); }
        }
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(crop!, "image/jpeg");
    }
}
