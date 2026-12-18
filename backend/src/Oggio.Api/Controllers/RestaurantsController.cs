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
}
