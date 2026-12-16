using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

[ApiController]
public sealed class AccountController(AccountStore accounts, ExportStore exports, ILogger<AccountController> logger)
    : ControllerBase
{
    // L2-218 criterion 8: the log names the acting session only by a hash that means nothing elsewhere.
    private static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    /// <summary>
    /// L2-218: closes the account the cookie names. A retry carrying the same key is answered as done,
    /// although the session it came from is gone.
    /// </summary>
    [HttpDelete("api/account")]
    public async Task<IActionResult> Delete([FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken token)
    {
        if (Request.Query.Count > 0) return Problem(statusCode: 400, detail: "This request takes nothing.");
        if (Request.ContentLength > 0 || Request.ContentLength == null && await Request.Body.ReadAsync(new byte[1], token) > 0)
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, detail: "This request takes nothing.");
        var hash = Guid.TryParse(key, out var unique) ? BrowserSession.Hash(unique.ToString()) : null;
        if (AccountSession.Current(HttpContext) is not { } caller)
        {
            if (hash == null || !await accounts.WasErased(hash, token)) return Problem(statusCode: 401);
            Forget(null);
            return NoContent();
        }

        var actor = Convert.ToHexString(HMACSHA256.HashData(Salt, Encoding.UTF8.GetBytes(caller.Session)))[..16];
        try
        {
            // Once asked, it finishes even if the visitor leaves the page.
            var erased = await accounts.Erase(caller.Account, hash, CancellationToken.None);
            if (erased != null)
                logger.LogInformation(
                    "Account deleted: session {Session}, sessions {Sessions}, subscriptions {Subscriptions}, " +
                    "plans {Plans}, household {Household}, done.",
                    actor, erased.Sessions, erased.Subscriptions, erased.Plans, erased.Household);
            Forget(erased?.HouseholdId);
            return NoContent();
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            logger.LogWarning("Account deletion failed: session {Session} ({Kind}). Nothing was removed.",
                actor, ex.GetType().Name);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "Nothing was deleted.");
        }
    }

    /// <summary>
    /// Clears the session, and the household cookie when it opened the household that went. A browser's
    /// own anonymous household is left alone.
    /// </summary>
    private void Forget(string? household)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Cookies.Append(AccountCookies.Session, "", AccountCookies.Expired);
        Response.Cookies.Append(AccountCookies.SignedIn, "", AccountCookies.SignedInExpired);
        if (household == null || Request.Cookies[BrowserSession.Cookie] is not { Length: 64 } raw) return;
        // A lent key opened only this household; an original cookie is its hash.
        if (AccountCookies.IsKey(raw) || BrowserSession.Hash(raw) == household)
            Response.Cookies.Append(BrowserSession.Cookie, "", AccountCookies.Expired);
    }

    /// <summary>
    /// L2-176: who is signed in on this browser. The account is the session's own: no identifier is
    /// read from the request, and no Google identifier, token or session value is returned.
    /// </summary>
    [HttpGet("api/account")]
    public async Task<IActionResult> Get(CancellationToken token)
    {
        if (AccountSession.Current(HttpContext) is not { } signedIn || await accounts.Find(signedIn.Account, token) is not { } account)
            throw new UnauthorizedAccessException();
        var profile = new Dictionary<string, object?>
        {
            ["name"] = account.Name, ["email"] = account.Email,
            ["pictureUrl"] = GoogleSignIn.Picture(account.PictureUrl), ["createdAt"] = account.CreatedAt,
        };
        // L2-213 criterion 9: the only addition, and only while a file can be asked for.
        if (exports.Available)
        {
            var (status, requestedAt) = await exports.Current(account.Id, token);
            profile["export"] = new { status, requestedAt };
        }
        return Ok(profile);
    }
}
