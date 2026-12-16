using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/events/{eventId}/score")]
public sealed class AdminScoresController(AdminCatalogue catalogue, AdminScores scores, RescoreLimits limits)
    : ControllerBase
{
    [HttpGet]
    public async Task<ScorePage> Read(string eventId, CancellationToken token) =>
        await scores.Page(await Event(eventId, token), token);

    [HttpPost("rescore")]
    public async Task<ActionResult<Rescored>> Rescore(string eventId, CancellationToken token)
    {
        var item = await Event(eventId, token);
        using var turn = limits.Enter(User.FindFirstValue(ClaimTypes.NameIdentifier)!, item.Id);
        if (turn == null)
        {
            Response.Headers.RetryAfter = "60";
            return Problem(statusCode: 429, detail: "Too many re-scores. Try again shortly.");
        }
        var result = await scores.Rescore(item, token);
        return result == null ? Problem(statusCode: 502, detail: "Couldn’t re-score.") : result;
    }

    private async Task<AdminEvent> Event(string id, CancellationToken token)
    {
        await catalogue.Load(token);
        return await catalogue.Require(id, token);
    }
}
