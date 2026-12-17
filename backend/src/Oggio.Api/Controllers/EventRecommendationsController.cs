using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application.Recommendations;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>Upcoming events like one event, for anyone (L2-344).</summary>
[ApiController, Route("api/events/{id}/recommendations")]
public sealed class EventRecommendationsController(IMediator bus) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(string id, [FromQuery] string? limit, CancellationToken token) =>
        EventAddress.Id(id) == id &&
        await bus.Send(new GetSimilarEvents(id, int.TryParse(limit, out var count) ? count : SimilarEvents.Most), token) is { } answer
            ? File(answer, "application/json") : NotFound();
}
