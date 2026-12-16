using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

/// <summary>L2-201 and L2-204: the account's devices. The account comes from the cookie alone.</summary>
[ApiController]
[Route("api/account/sessions")]
public sealed class SessionsController(AccountStore accounts, ILogger<SessionsController> logger) : ControllerBase
{
    // L2-207: the audit names the acting session only by a hash that means nothing outside this server.
    private static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    private SignedIn? Caller => AccountSession.Current(HttpContext);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token) =>
        Caller is { } caller
            ? Ok(new { sessions = await accounts.Sessions(caller.Account, caller.Session, token) })
            : Problem(statusCode: 401);

    [HttpPost("revoke-others")]
    public async Task<IActionResult> RevokeOthers(CancellationToken token)
    {
        if (Caller is not { } caller) return Problem(statusCode: 401);
        if (Request.Query.Count > 0) return Problem(statusCode: 400, detail: "This request takes nothing.");
        if (Request.ContentLength > 0 || Request.ContentLength == null && await Request.Body.ReadAsync(new byte[1], token) > 0)
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, detail: "This request takes nothing.");

        var actor = Convert.ToHexString(HMACSHA256.HashData(Salt, Encoding.UTF8.GetBytes(caller.Session)))[..16];
        try
        {
            // L2-203: once asked, it finishes even if the visitor leaves the page.
            var ended = await accounts.RevokeOthers(caller.Account, caller.Session, CancellationToken.None);
            if (ended > 0) Audit(actor, ended, "ended");
            Response.Headers.CacheControl = "no-store";
            return Ok(new { signedOut = ended, sessions = await accounts.Sessions(caller.Account, caller.Session, token) });
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            Audit(actor, 0, "failed");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "Couldn’t sign them out. Please try again.");
        }
    }

    private void Audit(string actor, int count, string result) =>
        logger.LogInformation("Signed out other devices: session {Session}, ended {Count}, {Result}.", actor, count, result);
}
