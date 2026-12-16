using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;
using Oggio.Application.Households;
using Oggio.Domain;
using System.Security.Cryptography;
using System.Text.Json;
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
        if (session.Created)
        {
            Response.Cookies.Append(BrowserSession.Cookie, raw, BrowserSession.Options);
            // L2-160: a signed-in family's new household opens wherever the account signs in.
            if (AccountSession.Current(HttpContext) is { } signedIn)
                await HttpContext.RequestServices.GetRequiredService<AccountStore>().Attach(signedIn.Account, BrowserSession.Hash(raw), token);
        }
        return Ok(session.State);
    }

    [HttpGet("household")]
    public async Task<ActionResult<Journey>> Get(CancellationToken token) =>
        Ok(await bus.Send(new GetHousehold(HttpContext.Require()), token));

    [HttpPost("location")]
    public async Task<IActionResult> Preview([FromBody] string[] values, CancellationToken token) =>
        Ok(new { placeName = await bus.Send(new PreviewLocation(HttpContext.Require(), values), token) });

    [HttpPut("steps/{key}")]
    public async Task<ActionResult<Journey>> SaveStep(string key, [FromBody] JsonElement answer, CancellationToken token,
        [FromQuery] bool returnToHousehold = false)
    {
        var id = HttpContext.Require();
        if (returnToHousehold && answer.ValueKind == JsonValueKind.Object)
        {
            try { return Ok(await bus.Send(new EditGroup(id, GroupBody.Read(key, answer)), token)); }
            catch (InvalidAnswers error)
            {
                return Problem(statusCode: 400, detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["errors"] = error.Errors });
            }
        }
        // The existing setup screens still send single-question arrays after About.
        string[] values;
        if (key == "about" && GroupBody.Read(key, answer) is HouseholdEdit.About about)
            values = [about.Name ?? "", about.Home ?? ""];
        else if (GroupBody.Strings(answer) is { } items) values = items;
        else throw new ArgumentException("Check your answer.");
        return Ok(await bus.Send(new SaveStep(id, key, values, returnToHousehold), token));
    }

    [HttpDelete("household")]
    public async Task<IActionResult> Delete(CancellationToken token)
    {
        var id = HttpContext.Require();
        await bus.Send(new DeleteHousehold(id), token);
        // The account tables are read only once accounts are switched on.
        if (HttpContext.RequestServices.GetRequiredService<GoogleSignIn>().Configured)
            await HttpContext.RequestServices.GetRequiredService<AccountStore>().Forget(id, token);
        Response.Cookies.Delete(BrowserSession.Cookie, new CookieOptions { Secure = true, Path = "/" });
        return NoContent();
    }
}
