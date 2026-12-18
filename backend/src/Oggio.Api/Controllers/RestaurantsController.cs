using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

/// <summary>L2-375: published restaurants for anyone, with or without a household.</summary>
[ApiController, Route("api/restaurants")]
public sealed class RestaurantsController(PublicRestaurants restaurants) : ControllerBase
{
    [HttpGet]
    public async Task<object> List(string? area, string? cuisine, int? price, bool openNow, CancellationToken token) =>
        new { restaurants = await restaurants.List(area, cuisine, price, openNow, token) };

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
