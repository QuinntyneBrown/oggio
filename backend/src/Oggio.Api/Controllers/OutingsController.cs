using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application.Outings;
using Oggio.Domain;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class OutingsController(IMediator bus) : ControllerBase
{
    [HttpGet("today")]
    public async Task<ActionResult<OutingDay>> Today(CancellationToken token) =>
        Ok(await bus.Send(new GetToday(HttpContext.Require()), token));

    // Days stays a string so a malformed count falls back to the default range instead of failing binding.
    [HttpGet("forecast")]
    public async Task<ActionResult<OutingDay[]>> Forecast([FromQuery] string? days, CancellationToken token) =>
        Ok(await bus.Send(new GetForecast(HttpContext.Require(), int.TryParse(days, out var count) ? count : 0), token));

    [HttpGet("discovery")]
    public async Task<ActionResult<DiscoveryWindow>> Discover([FromQuery] string? days, CancellationToken token) =>
        Ok(await bus.Send(new GetDiscovery(HttpContext.Require(), int.TryParse(days, out var count) ? count : 0), token));
}
