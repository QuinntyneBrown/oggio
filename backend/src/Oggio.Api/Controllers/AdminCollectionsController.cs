using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Email;
using Oggio.Application.Collections;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/collections")]
public sealed class AdminCollectionsController(AdminCollections collections) : ControllerBase
{
    [HttpGet]
    public Task<CollectionList> List(CancellationToken token) => collections.List(token);

    /// <summary>L2-384 criterion 8: which collection leads the Collections page. A null slug leaves the newest first.</summary>
    [HttpGet("featured")]
    public async Task<object> Featured([FromServices] Oggio.Infrastructure.FamilyDb db, CancellationToken token) =>
        new { slug = await FeaturedCollection.Slug(db, token), order = await FeaturedCollection.Order(db, token) };

    public record FeaturedChoice(string? Slug, string[]? Order = null);

    [HttpPut("featured")]
    public async Task<ActionResult> SetFeatured(FeaturedChoice choice, [FromServices] Oggio.Infrastructure.FamilyDb db, CancellationToken token)
    {
        var slug = string.IsNullOrWhiteSpace(choice.Slug) ? null : choice.Slug.Trim();
        var published = (await collections.List(token)).Rows.Where(row => row.Status == "published").Select(row => row.Slug).ToHashSet();
        if (slug is not null && !published.Contains(slug))
            return BadRequest(new { problems = new[] { "Choose a published collection." } });
        var order = choice.Order?.Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToArray();
        if (order is not null && order.Any(x => !published.Contains(x)))
            return BadRequest(new { problems = new[] { "Order only published collections." } });
        await FeaturedCollection.Save(db, slug, token, order);
        return Ok(new { slug, order = await FeaturedCollection.Order(db, token) });
    }

    [HttpGet("{id:guid}")]
    public Task<CollectionDetail> Read(Guid id, CancellationToken token) => collections.Read(id, token);

    [HttpGet("{id:guid}/email")]
    public Task<CollectionEmailSummary> Email(Guid id, CancellationToken token) => collections.Email(id, token);

    /// <summary>Sends the next email to the signed-in admin only. It changes nothing else (L2-337 criterion 7).</summary>
    [HttpPost("{id:guid}/email/test")]
    public async Task<ActionResult> Test(Guid id, [FromServices] AdminDirectory directory, [FromServices] DeliveryLimits limits,
        [FromServices] MailAllowance allowance, [FromServices] IMailSender sender, CancellationToken token)
    {
        try
        {
            var mail = await collections.TestEmail(id, token);
            if (limits.TestEmail(directory.Me.Id) is { } wait)
            {
                Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                return Problem(statusCode: 429, detail: "You can send 5 tests an hour. Try again later.");
            }
            if (!await allowance.TryTakeForExport(token)) return Busy();
            await sender.Send(mail, token);
            return Accepted();
        }
        catch (CannotTestException reason) { return Problem(statusCode: 409, detail: reason.Message); }
        catch (TransientMailException) { return Busy(); }
    }

    private ObjectResult Busy() => Problem(statusCode: 503, detail: "Email is busy. Try again in a minute.");

    [HttpGet("{id:guid}/page")]
    public async Task<FileContentResult> Preview(Guid id, CancellationToken token) =>
        File(await collections.Preview(id, token), "application/json; charset=utf-8");

    [HttpGet("heroes")]
    public Task<HeroChoice[]> Heroes(CancellationToken token) => collections.Heroes(token);

    [HttpPost("heroes")]
    [RequestSizeLimit(PhotoUpload.MaximumBytes + 64 * 1024)]
    public async Task<HeroChoice> Upload(IFormFile? file, CancellationToken token) =>
        await collections.Upload(await HeroUpload.Read(file, token), token);

    /// <summary>A generated draft becomes a hero upload (L2-365).</summary>
    [HttpPost("heroes/generated")]
    public Task<ActionResult<HeroChoice>> Generated(AdminEventsController.UseGenerated request,
        [FromServices] GeneratedImages generated, CancellationToken token) =>
        AdminGeneratedImagesController.Answer(this, () => collections.Keep(generated, request.ImageId, token));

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
