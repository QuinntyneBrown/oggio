using Mediator;
using Oggio.Application.Commitments;
namespace Oggio.Api;

public static class PlanEndpoints
{
    public static void MapPlans(this WebApplication app)
    {
        var plans = app.MapGroup("/api/commitments");
        plans.MapGet("/", async (HttpContext context, IMediator bus, CancellationToken token) => TypedResults.Ok(await bus.Send(new GetPlans(context.Require()), token)));
        plans.MapPost("/", async (PlanInput input, HttpContext context, IMediator bus, CancellationToken token) =>
        {
            var plan = await bus.Send(new SavePlan(context.Require(), null, input), token);
            return TypedResults.Created($"/api/commitments/{plan.Id}", plan);
        });
        plans.MapPut("/{id:guid}", async (Guid id, PlanInput input, HttpContext context, IMediator bus, CancellationToken token) => TypedResults.Ok(await bus.Send(new SavePlan(context.Require(), id, input), token)));
        plans.MapDelete("/{id:guid}", async (Guid id, HttpContext context, IMediator bus, CancellationToken token) =>
        {
            await bus.Send(new DeletePlan(context.Require(), id), token);
            return TypedResults.NoContent();
        });
    }
}
