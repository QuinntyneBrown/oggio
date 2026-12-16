using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

/// <summary>L2-201: where the signed-in account is signed in. The account comes from the cookie alone.</summary>
[ApiController]
[Route("api/account/sessions")]
public sealed class SessionsController(AccountStore accounts) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token) =>
        AccountSession.Current(HttpContext) is { } caller
            ? Ok(new { sessions = await accounts.Sessions(caller.Account, caller.Session, token) })
            : Problem(statusCode: 401);
}
