using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

/// <summary>L2-213: asks for the account's data. The account comes from the cookie alone.</summary>
[ApiController]
public sealed class ExportController(ExportStore exports, ExportSeal seal,
    ILogger<ExportController> logger) : ControllerBase
{
    public sealed record Link(string? Token);

    /// <summary>L2-214 criterion 3: what the page says about a file. Asking uses nothing.</summary>
    [HttpPost("api/account/export/details")]
    public async Task<IActionResult> Details(Link link, CancellationToken token)
    {
        if (AccountSession.Current(HttpContext) is not { } caller) return Problem(statusCode: 401);
        return await exports.Find(caller.Account, link.Token, token) is { } found
            ? Ok(new { size = found.Size }) : Problem(statusCode: 404);
    }

    /// <summary>
    /// L2-214: sends the file once. The token travels in the body, and every reason to refuse it gets
    /// the same answer, so a link cannot be probed.
    /// </summary>
    [HttpPost("api/account/export/download")]
    public async Task<IActionResult> Download(Link link, CancellationToken token)
    {
        if (AccountSession.Current(HttpContext) is not { } caller) return Problem(statusCode: 401);
        if (await exports.Find(caller.Account, link.Token, token) is not { } found || !await exports.Claim(found, token))
            return Problem(statusCode: 404);
        var actor = ExportAudit.Actor(caller.Account);
        var sent = false;
        try
        {
            var content = seal.Open(found.File!);
            Response.ContentType = "application/json";
            Response.ContentLength = content.Length;
            Response.Headers.ContentDisposition = $"attachment; filename=\"{found.FileName}\"";
            Response.Headers.CacheControl = "no-store";
            Response.Headers.XContentTypeOptions = "nosniff";
            await Response.Body.WriteAsync(content, token);
            // Flushing leaves the compression trailer unwritten. Finish it while the claim is held.
            await Response.CompleteAsync();
            sent = !HttpContext.RequestAborted.IsCancellationRequested;
        }
        finally
        {
            if (sent) await exports.Use(found.Id);
            else await exports.Release(found.Id);
            logger.LogInformation("Export download: account {Account}, {Size} bytes, {Result}.",
                actor, found.Size, sent ? "sent" : "cut short");
        }
        return new EmptyResult();
    }

    [HttpPost("api/account/export")]
    public async Task<IActionResult> Ask(CancellationToken token)
    {
        if (AccountSession.Current(HttpContext) is not { } caller) return Problem(statusCode: 401);
        if (!exports.Available) return Problem(statusCode: 404);
        if (Request.Query.Count > 0) return Problem(statusCode: 400, detail: "This request takes nothing.");
        if (Request.ContentLength > 0 || Request.ContentLength == null && await Request.Body.ReadAsync(new byte[1], token) > 0)
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, detail: "This request takes nothing.");

        var asked = await exports.Request(caller.Account, token);
        logger.LogInformation("Export request: account {Account}, {Size} bytes, {Result}.",
            ExportAudit.Actor(caller.Account), 0, asked.Wait != null ? "limited" : asked.Already ? "existing" : "queued");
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
