using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/films")]
public sealed class FilmFeedController(AdminDirectory directory, FilmFeed feed) : ControllerBase
{
    public record ConnectRequest(string? Token);

    [HttpGet]
    public Task<object> Index(CancellationToken token) => feed.View(token);

    [HttpPost]
    public Task<IActionResult> Connect(ConnectRequest request, CancellationToken token) =>
        request.Token is { Length: >= 8 and <= 4096 } key && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')
            ? Run(key, token) : Task.FromResult<IActionResult>(BadRequest());

    [HttpPost("run")]
    public Task<IActionResult> Refresh(CancellationToken token) => Run(null, token);

    private async Task<IActionResult> Run(string? key, CancellationToken token)
    {
        if (directory.Me.Role != "Owner") return Forbid();
        if (!await feed.Refresh(key, false, token)) return StatusCode(502);
        return Ok(await feed.View(token));
    }

    [HttpPut]
    public async Task<IActionResult> Save(FilmSettings settings, CancellationToken token)
    {
        if (directory.Me.Role != "Owner") return Forbid();
        if (!await feed.Save(settings, token)) return BadRequest();
        return Ok(await feed.View(token));
    }
}

[ApiController]
public sealed class FilmPostersController(FamilyDb db) : ControllerBase
{
    [HttpGet("api/films/{id:int}/poster")]
    public async Task<IActionResult> Poster(int id, CancellationToken token) =>
        await db.AdminDocuments.FindAsync([FilmFeed.PosterKey(id)], token) is { } row
            ? File(JsonSerializer.Deserialize<byte[]>(row.Data)!, "image/jpeg") : NotFound();
}
