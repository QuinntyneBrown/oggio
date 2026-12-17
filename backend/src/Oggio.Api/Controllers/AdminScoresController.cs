using Oggio.Infrastructure;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/events/{eventId}/score")]
public sealed class AdminScoresController(AdminCatalogue catalogue, AdminScores scores, RescoreLimits limits,
    AdminDirectory directory)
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

    public record SetOverride(int? Number, string? Reason, Guid Version);
    public record Seen(Guid Version);

    [HttpPut("override")]
    public async Task<ScorePage> Override(string eventId, SetOverride request, CancellationToken token)
    {
        var reason = string.Concat((request.Reason ?? "").Where(c => !char.IsControl(c))).Trim();
        if (request.Number is not (>= 0 and <= 100) || reason.Length is < 20 or > 280)
            throw new ArgumentException("Choose a score from 0 to 100 and say why in 20 to 280 characters.");
        return await scores.Decide(await Event(eventId, token), request.Version,
            (state, at) => state.Overridden(request.Number.Value, reason, directory.Me.Name, at), token);
    }

    [HttpPost("revert")]
    public async Task<ScorePage> Revert(string eventId, Seen request, CancellationToken token) =>
        await scores.Decide(await Event(eventId, token), request.Version,
            (state, at) => state.Reverted(directory.Me.Name, at), token);

    [HttpPost("accept")]
    public async Task<ScorePage> Accept(string eventId, Seen request, CancellationToken token) =>
        await scores.Decide(await Event(eventId, token), request.Version,
            (state, at) => state.Accepted(directory.Me.Name, at), token);

    private async Task<AdminEvent> Event(string id, CancellationToken token)
    {
        await catalogue.Load(token);
        return await catalogue.Require(id, token);
    }
}
