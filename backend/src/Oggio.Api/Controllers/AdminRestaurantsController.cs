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

    private Task<ActionResult> Move(Guid id, string status, CancellationToken token) =>
        Answer(async () => await restaurants.Change(id, status, token) is { } moved ? Ok(moved) : NotFound());

    private async Task<ActionResult> Answer(Func<Task<ActionResult>> action)
    {
        try { return await action(); }
        catch (RestaurantProblems bad) { return BadRequest(new { problems = bad.Problems }); }
        catch (RestaurantIncomplete incomplete) { return Conflict(new { missing = incomplete.Missing }); }
    }
}
