using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

[ApiController, Route("api/scores")]
public sealed class ScoresController(IScores scores) : ControllerBase
{
    // A score is a public fact about an event, so no household is read.
    [HttpGet("{eventId}")]
    public Task<ScoreBreakdown> Read(string eventId, CancellationToken token) =>
        scores.Breakdown(eventId.ToLowerInvariant(), token);
}
