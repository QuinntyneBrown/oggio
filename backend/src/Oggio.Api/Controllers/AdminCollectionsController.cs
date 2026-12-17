using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/collections")]
public sealed class AdminCollectionsController(AdminCollections collections) : ControllerBase
{
    [HttpGet]
    public Task<CollectionList> List(CancellationToken token) => collections.List(token);

    [HttpGet("{id:guid}")]
    public Task<CollectionDetail> Read(Guid id, CancellationToken token) => collections.Read(id, token);

    [HttpGet("{id:guid}/email")]
    public Task<CollectionEmailSummary> Email(Guid id, CancellationToken token) => collections.Email(id, token);

    [HttpGet("{id:guid}/page")]
    public async Task<FileContentResult> Preview(Guid id, CancellationToken token) =>
        File(await collections.Preview(id, token), "application/json; charset=utf-8");

    [HttpGet("heroes")]
    public Task<HeroChoice[]> Heroes(CancellationToken token) => collections.Heroes(token);

    [HttpPost("heroes")]
    [RequestSizeLimit(PhotoUpload.MaximumBytes + 64 * 1024)]
    public async Task<HeroChoice> Upload(IFormFile? file, CancellationToken token) =>
        await collections.Upload(await HeroUpload.Read(file, token), token);

    // A list of a hundred is too long for an address, so the search is posted.
    [HttpPost("events/search")]
    public Task<CollectionEvent[]> Search(CollectionEventSearch search, CancellationToken token) => collections.Search(search, token);

    [HttpPost("events/match")]
    public Task<ActionResult<CollectionRuleMatch>> Match(CollectionRuleText typed, CancellationToken token) =>
        Answer(() => collections.Match(typed.Rule, token));

    [HttpPut("{id:guid}")]
    public Task<ActionResult<CollectionDetail>> Save(Guid id, CollectionDetails details, CancellationToken token) =>
        Answer(() => collections.Save(id, details, token));

    [HttpPost("{id:guid}/publish")]
    public Task<ActionResult<CollectionDetail>> Publish(Guid id, PublishRequest request, CancellationToken token) =>
        Answer(() => collections.Save(id, request, token));

    [HttpPost("{id:guid}/unschedule")]
    public Task<ActionResult<CollectionDetail>> Unschedule(Guid id, CollectionVersion opened, CancellationToken token) =>
        Answer(() => collections.Unschedule(id, opened.Version, token));

    [HttpPost("{id:guid}/unpublish")]
    public Task<ActionResult<CollectionDetail>> Unpublish(Guid id, CollectionVersion opened, CancellationToken token) =>
        Answer(() => collections.Unpublish(id, opened.Version, token));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, [FromQuery] int version, CancellationToken token)
    {
        try { await collections.Delete(id, version, token); }
        catch (StaleCollectionException stale) { return Conflict(stale); }
        return NoContent();
    }

    private async Task<ActionResult<T>> Answer<T>(Func<Task<T>> change)
    {
        try { return await change(); }
        catch (CollectionFieldException broken)
        {
            return Problem(statusCode: 400, detail: broken.Message, extensions: new Dictionary<string, object?> { ["field"] = broken.Field });
        }
        catch (StaleCollectionException stale) { return Conflict(stale); }
    }

    private ObjectResult Conflict(StaleCollectionException stale) => Problem(statusCode: 409, detail: stale.Message,
        extensions: new Dictionary<string, object?> { ["actor"] = stale.Last.Actor, ["at"] = stale.Last.At });

    [HttpPost]
    public async Task<ActionResult<CollectionRow>> Create(NewCollection request, CancellationToken token)
    {
        try
        {
            var made = await collections.Create(request.Name, token);
            return CreatedAtAction(nameof(Read), new { id = made.Id }, made);
        }
        catch (TakenSlugException taken) { return Problem(statusCode: 409, detail: taken.Message); }
    }
}
