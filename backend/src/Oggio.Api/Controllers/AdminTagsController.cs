using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

/// <summary>L2-392: tags on events, restaurants and films. Only a signed-in admin on the Admin host reaches this.</summary>
[ApiController, Authorize, AdminWrites, Route("api/admin/tags")]
public sealed class AdminTagsController(AdminTags tags, AdminDirectory directory, ItemTagStore store,
    Application.Collections.CollectionEvents rules) : ControllerBase
{
    public sealed record SaveTags(string?[]? Tags);

    [HttpGet]
    public async Task<object> InUse(CancellationToken token) => new { tags = await tags.InUse(token) };

    [HttpGet("items")]
    public async Task<object> Items([FromQuery] string[]? tag, [FromQuery] string? match, [FromQuery] string[]? without, CancellationToken token) =>
        new { items = await tags.Items(tag ?? [], match == "any", without ?? [], token) };

    [HttpGet("{kind}/{id}")]
    public async Task<ActionResult> Read(string kind, string id, CancellationToken token) =>
        await tags.Find(kind, id, token) is { } item ? Ok(new { tags = await store.Of(kind, item, token) }) : NotFound();

    [HttpPut("{kind}/{id}")]
    public async Task<ActionResult> Save(string kind, string id, SaveTags request, CancellationToken token)
    {
        if (await tags.Find(kind, id, token) is not { } item) return NotFound();
        // Nothing is stored unless every tag is valid.
        var (cleaned, problem) = TagRules.Check(request.Tags ?? []);
        if (problem != null) return BadRequest(new { problems = new[] { problem } });
        var stored = await store.Replace(kind, item, cleaned, directory.Me.Name, token);
        // A collection's rule can read tags, so this replica's next answer reads them again (L2-396).
        rules.TagsChanged();
        return Ok(new { tags = stored });
    }
}
