using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Route("api/home-pick")]
public sealed class HomePickController(AdminCatalogue catalogue, IConfiguration config) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Pick(CancellationToken token)
    {
        // Before the first editor signs in, use the exact bundled editorial pick.
        if (!AdminServices.Configured(config)) return NoContent();
        await catalogue.Load(token);
        var item = catalogue.Home;
        if (item == AdminEvent.Original || item.Cover is not { } cover) return NoContent();
        var image = cover.Id == "original" ? cover.Src : $"/api/home-pick/photo/{cover.Id}";
        return Ok(new { item.Title, date = item.IsoDate, when = item.Time, location = item.Venue,
            item.Cost, image, cover.Alt });
    }

    [HttpGet("photo/{id:guid}")]
    public async Task<IActionResult> Photo(Guid id, CancellationToken token)
    {
        if (!AdminServices.Configured(config)) return NotFound();
        await catalogue.Load(token);
        var photo = await catalogue.Photo(id, true, token);
        return photo == null ? NotFound() : File(photo.Bytes, photo.ContentType);
    }
}
