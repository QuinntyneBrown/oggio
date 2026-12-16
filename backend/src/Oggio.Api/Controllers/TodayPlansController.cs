using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application.Commitments;
using Oggio.Domain;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api/today/plans")]
public sealed class TodayPlansController(IMediator bus) : ControllerBase
{
    public sealed record Input(string? EventId);
    public sealed record Plan(Guid Id, string Title, string Venue, DateOnly Date, DateTimeOffset Start,
        DateTimeOffset End, string EventId);
    public sealed record Clash(string Title, DateTimeOffset Start, DateTimeOffset End);

    [HttpPost]
    public async Task<IActionResult> Add(Input input, CancellationToken token)
    {
        var answer = await bus.Send(new AddTodayPlan(HttpContext.Require(), input.EventId), token);
        if (answer.Outcome == TodayPlanOutcome.Gone) return Problem(statusCode: 410);
        var plan = answer.Plan!;
        if (answer.Outcome == TodayPlanOutcome.Clash)
            return Conflict(new { clashesWith = new Clash(plan.Title, plan.Start, plan.End) });
        var body = new Plan(plan.Id, plan.Title, plan.Venue, plan.Date, plan.Start, plan.End, plan.EventId);
        return answer.Outcome == TodayPlanOutcome.Created ? Created($"/api/today/plans/{plan.Id}", body) : Ok(body);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken token)
    {
        await bus.Send(new RemoveTodayPlan(HttpContext.Require(), id), token);
        return NoContent();
    }
}
