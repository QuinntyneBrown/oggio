using Mediator;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application.Commitments;
using Oggio.Domain;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api/commitments")]
public sealed class PlansController(IMediator bus) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Commitment[]>> List(CancellationToken token) =>
        Ok(await bus.Send(new GetPlans(HttpContext.Require()), token));

    [HttpPost]
    public async Task<ActionResult<Commitment>> Create(PlanInput input, CancellationToken token)
    {
        var plan = await bus.Send(new SavePlan(HttpContext.Require(), null, input), token);
        return Created($"/api/commitments/{plan.Id}", plan);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Commitment>> Update(Guid id, PlanInput input, CancellationToken token) =>
        Ok(await bus.Send(new SavePlan(HttpContext.Require(), id, input), token));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken token)
    {
        await bus.Send(new DeletePlan(HttpContext.Require(), id), token);
        return NoContent();
    }
}
