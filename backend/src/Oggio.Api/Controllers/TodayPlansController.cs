using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json.Serialization;
using Oggio.Application.Commitments;
using Oggio.Domain;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api/today/plans")]
public sealed class TodayPlansController(IMediator bus, IMemoryCache known) : ControllerBase
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record Input(string? EventId);
    public sealed record Plan(Guid Id, string Title, string Venue, DateOnly Date, DateTimeOffset Start,
        DateTimeOffset End, string EventId);
    public sealed record Clash(string Title, DateTimeOffset Start, DateTimeOffset End);

    [HttpGet]
    public async Task<ActionResult<Plan[]>> List(CancellationToken token) =>
        Ok((await bus.Send(new GetTodayPlans(HttpContext.Require()), token)).Select(Body));

    [HttpPost]
    public async Task<IActionResult> Add(Input input, CancellationToken token)
    {
        TodayPlanAnswer answer;
        try
        {
            answer = await bus.Send(new AddTodayPlan(HttpContext.Require(), input.EventId), token);
        }
        catch (KeyNotFoundException) when (known.TryGetValue(("outing", input.EventId), out _))
        {
            return Problem(statusCode: 410);
        }
        if (answer.Outcome == TodayPlanOutcome.Gone) return Problem(statusCode: 410);
        if (answer.Weekly is { } weekly)
            return Conflict(new { clashesWith = new { title = weekly.Name, weekly.Start, weekly.End } });
        var plan = answer.Plan!;
        if (answer.Outcome == TodayPlanOutcome.Clash)
            return Conflict(new { clashesWith = new Clash(plan.Title, plan.Start, plan.End) });
        var body = Body(plan);
        return answer.Outcome == TodayPlanOutcome.Created ? Created($"/api/today/plans/{plan.Id}", body) : Ok(body);
    }

    private static Plan Body(TodayPlan plan) =>
        new(plan.Id, plan.Title, plan.Venue, plan.Date, plan.Start, plan.End, plan.EventId);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken token)
    {
        await bus.Send(new RemoveTodayPlan(HttpContext.Require(), id), token);
        return NoContent();
    }
}
