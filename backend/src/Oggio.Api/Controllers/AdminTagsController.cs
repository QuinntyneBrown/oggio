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
    public sealed record RenameTag(string? From, string? To);
    public sealed record DeleteTag(string? Tag);
    public sealed record StyleTag(string? Tag, string? Colour, string? Meaning);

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

    /// <summary>L2-399 criteria 2 and 3: renames a tag on every item, and merges it into a tag already in use.</summary>
    [HttpPost("rename")]
    public async Task<ActionResult> Rename(RenameTag request, CancellationToken token)
    {
        var from = TagRules.Clean(request.From);
        var to = TagRules.Clean(request.To);
        if (TagRules.Problem(to) is { } problem) return BadRequest(new { problems = new[] { problem } });
        if (!await store.Carried(from, token)) return NotFound(new { problems = new[] { TagRules.NobodyUses(from) } });
        await store.Rename(from, to, directory.Me.Name, token);
        return await Changed(token);
    }

    /// <summary>L2-399 criterion 4: takes a tag off every item and forgets its colour and meaning.</summary>
    [HttpPost("delete")]
    public async Task<ActionResult> Delete(DeleteTag request, CancellationToken token)
    {
        var tag = TagRules.Clean(request.Tag);
        if (!await store.Carried(tag, token)) return NotFound(new { problems = new[] { TagRules.NobodyUses(tag) } });
        await store.Delete(tag, directory.Me.Name, token);
        return await Changed(token);
    }

    /// <summary>L2-400: sets a tag's colour and what it means.</summary>
    [HttpPut("styles")]
    public async Task<ActionResult> Style(StyleTag request, CancellationToken token)
    {
        var tag = TagRules.Clean(request.Tag);
        var colour = (request.Colour ?? TagRules.Sand).Trim().ToLowerInvariant();
        var meaning = (request.Meaning ?? "").Trim();
        if (TagRules.StyleProblem(colour, meaning) is { } problem) return BadRequest(new { problems = new[] { problem } });
        if (!await store.Carried(tag, token)) return NotFound(new { problems = new[] { TagRules.NobodyUses(tag) } });
        await store.SetStyle(tag, colour, meaning, directory.Me.Name, token);
        return await Changed(token);
    }

    // Every replica and collection rule reads tags again (L2-399 criterion 5), and the page redraws from one answer.
    private async Task<ActionResult> Changed(CancellationToken token)
    {
        rules.TagsChanged();
        return Ok(new { tags = await tags.InUse(token) });
    }
}
