using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>L2-374: editors and owners keep restaurants. Everyone else gets 401, and a write needs the admin header.</summary>
[ApiController, Authorize, AdminWrites, Route("api/admin/restaurants")]
public sealed class AdminRestaurantsController(AdminRestaurants restaurants) : ControllerBase
{
    [HttpGet]
    public async Task<object> List(CancellationToken token) => new { restaurants = await restaurants.List(token) };

    /// <summary>L2-388 criterion 3: is this name already listed at this address?</summary>
    [HttpGet("listed")]
    public async Task<object> Listed(string? name, string? address, Guid? except, CancellationToken token) =>
        new { restaurant = await restaurants.Listed(name ?? "", address ?? "", except, token) };

    /// <summary>L2-389 criterion 7: how many restaurants feeds show. 0 turns them off.</summary>
    [HttpGet("feed")]
    public async Task<object> Feed([FromServices] PublicRestaurants feed, CancellationToken token) =>
        new { count = await feed.FeedCount(token), most = PublicRestaurants.MostInFeeds };

    public record FeedChoice(int Count);

    [HttpPut("feed")]
    public async Task<ActionResult> SetFeed(FeedChoice choice, [FromServices] PublicRestaurants feed, CancellationToken token)
    {
        if (choice.Count is < 0 or > PublicRestaurants.MostInFeeds)
            return BadRequest(new { problems = new[] { $"Choose a number from 0 to {PublicRestaurants.MostInFeeds}." } });
        await feed.SetFeedCount(choice.Count, token);
        return Ok(new { count = choice.Count, most = PublicRestaurants.MostInFeeds });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RestaurantView>> Read(Guid id, CancellationToken token) =>
        await restaurants.Read(id, token) is { } found ? found : NotFound();

    [HttpPost]
    public Task<ActionResult> Create(RestaurantDetails details, CancellationToken token) =>
        Answer(async () => Ok(await restaurants.Create(details, token)));

    [HttpPut("{id:guid}")]
    public Task<ActionResult> Save(Guid id, RestaurantDetails details, CancellationToken token) =>
        Answer(async () => await restaurants.Update(id, details, token) is { } saved ? Ok(saved) : NotFound());

    [HttpPost("{id:guid}/publish")]
    public Task<ActionResult> Publish(Guid id, CancellationToken token) => Move(id, RestaurantRules.Published, token);

    [HttpPost("{id:guid}/unpublish")]
    public Task<ActionResult> Unpublish(Guid id, CancellationToken token) => Move(id, RestaurantRules.Draft, token);

    [HttpPost("{id:guid}/close")]
    public Task<ActionResult> Close(Guid id, CancellationToken token) => Move(id, RestaurantRules.Closed, token);

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Remove(Guid id, CancellationToken token) =>
        await restaurants.Remove(id, token) ? NoContent() : NotFound();

    public record PhotoChange(string? Alt, bool? Cover);
    public record UseGenerated(string? ImageId);

    [HttpPost("{id:guid}/photos")]
    [RequestSizeLimit(PhotoUpload.MaximumBytes + 64 * 1024)]
    public Task<ActionResult> AddPhoto(Guid id, IFormFile? file, [FromServices] AdminDirectory directory, [FromServices] TimeProvider clock,
        CancellationToken token) => Answer(async () =>
    {
        var (photo, _) = await PhotoUpload.Read(file, directory.Me.Name, clock.GetUtcNow(), token);
        return await restaurants.AddPhoto(id, photo, token) is { } saved ? Ok(saved) : NotFound();
    });

    [HttpPost("{id:guid}/photos/generated")]
    public Task<ActionResult<RestaurantView>> AddGenerated(Guid id, UseGenerated request, [FromServices] GeneratedImages generated,
        CancellationToken token) => AdminGeneratedImagesController.Answer<RestaurantView>(this, async () =>
            await restaurants.AddGenerated(id, generated, request.ImageId, token) ?? throw new GenerationProblemException(404, "No such restaurant."));

    [HttpPut("{id:guid}/photos/{photoId:guid}")]
    public Task<ActionResult> ChangePhoto(Guid id, Guid photoId, PhotoChange change, CancellationToken token) =>
        Answer(async () => await restaurants.ChangePhoto(id, photoId, change.Alt, change.Cover, token) is { } saved ? Ok(saved) : NotFound());

    [HttpDelete("{id:guid}/photos/{photoId:guid}")]
    public async Task<ActionResult> RemovePhoto(Guid id, Guid photoId, CancellationToken token) =>
        await restaurants.RemovePhoto(id, photoId, token) is { } saved ? Ok(saved) : NotFound();

    private Task<ActionResult> Move(Guid id, string status, CancellationToken token) =>
        Answer(async () => await restaurants.Change(id, status, token) is { } moved ? Ok(moved) : NotFound());

    private async Task<ActionResult> Answer(Func<Task<ActionResult>> action)
    {
        try { return await action(); }
        catch (RestaurantProblems bad) { return BadRequest(new { problems = bad.Problems }); }
        catch (RestaurantIncomplete incomplete) { return Conflict(new { missing = incomplete.Missing }); }
    }
}
