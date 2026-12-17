using Oggio.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Oggio.Application;

namespace Oggio.Api.Controllers;

[ApiController, Route("api/home-pick")]
public sealed class HomePickController(AdminCatalogue catalogue, IScores scores, IConfiguration config, IMemoryCache cache)
    : ControllerBase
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
        var score = (await scores.Read([item.Id], token)).GetValueOrDefault(item.Id) ?? new(null);
        return Ok(new { item.Title, date = item.IsoDate, when = item.Time, location = item.Venue,
            item.Cost, image, cover.Alt, item.Id, score });
    }

    [HttpGet("photo/{id:guid}")]
    public async Task<IActionResult> Photo(Guid id, int? width, int height, CancellationToken token)
    {
        if (!AdminServices.Configured(config)) return NotFound();
        await catalogue.Load(token);
        var photo = await catalogue.Photo(id, true, token);
        if (photo == null) return NotFound();
        if (width == null) return File(photo.Bytes, photo.ContentType);
        // Check publication even on a cache hit. An editor can withdraw a cover at any time.
        return await Preview(id, width.Value, height, () => new MemoryStream(photo.Bytes), token);
    }

    [HttpGet("photo/original")]
    public Task<IActionResult> Original(int width, int height, [FromServices] IWebHostEnvironment environment, CancellationToken token)
    {
        var path = AdminEvent.Original.Cover!.Src;
        var file = environment.WebRootFileProvider.GetFileInfo(path);
        // During local development the Angular dev server owns the bundled picture.
        if (!file.Exists) return Task.FromResult<IActionResult>(Redirect(path));
        return Preview(Guid.Empty, width, height, file.CreateReadStream, token);
    }

    private async Task<IActionResult> Preview(Guid id, int width, int height, Func<Stream> open, CancellationToken token)
    {
        // L2-168: fixed choices bound the number of cached variants of each immutable photo.
        if (width is not (448 or 576 or 688 or 896 or 1024 or 1376) || height is < 200 or > 1600 || height % 200 != 0)
            return BadRequest();
        var bytes = await PhotoUpload.Preview(cache, id, open, width, height, token);
        return File(bytes, "image/webp");
    }
}
