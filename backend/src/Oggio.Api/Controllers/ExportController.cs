using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

/// <summary>L2-213: asks for the account's data. The account comes from the cookie alone.</summary>
[ApiController]
public sealed class ExportController(ExportStore exports) : ControllerBase
{
    [HttpPost("api/account/export")]
    public async Task<IActionResult> Ask(CancellationToken token)
    {
        if (AccountSession.Current(HttpContext) is not { } caller) return Problem(statusCode: 401);
        if (!exports.Available) return Problem(statusCode: 404);
        if (Request.Query.Count > 0) return Problem(statusCode: 400, detail: "This request takes nothing.");
        if (Request.ContentLength > 0 || Request.ContentLength == null && await Request.Body.ReadAsync(new byte[1], token) > 0)
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, detail: "This request takes nothing.");

        var asked = await exports.Request(caller.Account, token);
        if (asked.Wait is { } wait)
        {
            Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Problem(statusCode: 429, detail: "You’ve asked for your data a few times today. Try again tomorrow.");
        }
        return asked.Already
            ? Ok(new { status = asked.Status, requestedAt = asked.RequestedAt, alreadyPending = true })
            : StatusCode(StatusCodes.Status202Accepted, new { status = asked.Status, requestedAt = asked.RequestedAt });
    }
}
