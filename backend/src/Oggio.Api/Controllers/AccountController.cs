using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

[ApiController]
public sealed class AccountController(AccountStore accounts, ExportStore exports) : ControllerBase
{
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
