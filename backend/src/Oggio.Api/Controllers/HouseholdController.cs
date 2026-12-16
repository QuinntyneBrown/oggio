using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application.Households;
using Oggio.Domain;
using System.Security.Cryptography;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class HouseholdController(IMediator bus, CreationLimiter limiter) : ControllerBase
{
    [HttpPost("household")]
    public async Task<ActionResult<Journey>> Open(CancellationToken token)
    {
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var session = await bus.Send(new OpenHousehold(BrowserSession.Current(HttpContext), BrowserSession.Hash(raw),
            () => limiter.TrySpend(CreationLimiter.Address(HttpContext))), token);
        if (session.Created) Response.Cookies.Append(BrowserSession.Cookie, raw, BrowserSession.Options);
        return Ok(session.State);
    }

    [HttpGet("household")]
    public async Task<ActionResult<Journey>> Get(CancellationToken token) =>
        Ok(await bus.Send(new GetHousehold(HttpContext.Require()), token));

    [HttpPost("location")]
    public async Task<IActionResult> Preview([FromBody] string[] values, CancellationToken token) =>
        Ok(new { placeName = await bus.Send(new PreviewLocation(HttpContext.Require(), values), token) });

    public sealed record AboutAnswer(string? Name, string? Home);

    [HttpPut("steps/about")]
    public async Task<ActionResult<Journey>> SaveAbout([FromBody] AboutAnswer answer, CancellationToken token) =>
        Ok(await bus.Send(new SaveStep(HttpContext.Require(), "about", [answer.Name ?? "", answer.Home ?? ""]), token));

    [HttpPut("steps/{key}")]
    public async Task<ActionResult<Journey>> SaveStep(string key, [FromBody] string[] values, CancellationToken token,
        [FromQuery] bool returnToHousehold = false) =>
        Ok(await bus.Send(new SaveStep(HttpContext.Require(), key, values, returnToHousehold), token));

    [HttpDelete("household")]
    public async Task<IActionResult> Delete(CancellationToken token)
    {
        await bus.Send(new DeleteHousehold(HttpContext.Require()), token);
        Response.Cookies.Delete(BrowserSession.Cookie, new CookieOptions { Secure = true, Path = "/" });
        return NoContent();
    }
}
