using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, AdminWrites, Authorize, Route("api/admin")]
public sealed class AdminAccountsController(AdminDirectory directory, Invitations invitations,
    IConfiguration config, IDataProtectionProvider dataProtection, CarouselVisibility visibility) : ControllerBase
{
    [AllowAnonymous, HttpGet("session")]
    public IActionResult Session()
    {
        string? deniedEmail = null;
        if (Request.Cookies[AdminServices.Denied] is { } denied)
        {
            try
            {
                deniedEmail = dataProtection.CreateProtector(AdminServices.Denied)
                    .ToTimeLimitedDataProtector().Unprotect(denied);
            }
            catch (CryptographicException) { /* expired or invalid */ }
            Response.Cookies.Delete(AdminServices.Denied, new CookieOptions { Secure = true });
        }
        return Ok(new { me = directory.Me, configured = AdminServices.Configured(config),
            emailInvites = invitations.Enabled,
            collections = config.GetValue<bool>("Collections:Enabled"),
            unfilteredCarousels = !visibility.Filter,
            imageGeneration = GeneratedImages.Available(config), deniedEmail });
    }

    [AllowAnonymous, HttpGet("google")]
    public IActionResult Google() => AdminServices.Configured(config)
        ? Challenge(new GoogleChallengeProperties { Prompt = "select_account", RedirectUri = "/events" },
            GoogleDefaults.AuthenticationScheme)
        : Redirect("/sign-in?state=error");

    [HttpPost("sign-out")]
    public async Task<IActionResult> EndSession()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("admins")]
    public ActionResult<AdminMember[]> List() => directory.List();

    public record InviteAdmin(string? Email, string? Role);

    [HttpPost("admins")]
    public async Task<ActionResult<AdminMember[]>> Invite(InviteAdmin invite, CancellationToken token)
    {
        if (directory.Me.Role != "Owner") return Forbid();
        var email = invite.Email?.Trim().ToLowerInvariant();
        if (!DirectoryEntry.ValidEmail(email) || invite.Role is not ("Owner" or "Editor"))
            return Problem(statusCode: 400, detail: "Choose a valid Google account email and role.");
        if (directory.List().Any(member => member.Email == email))
            return Problem(statusCode: 409, detail: "This account already has access or a pending invitation.");
        return await Send(email!, invite.Role, null, token);
    }

    [HttpPost("admins/{id}/resend")]
    public async Task<ActionResult<AdminMember[]>> Resend(string id, CancellationToken token)
    {
        if (directory.Me.Role != "Owner") return Forbid();
        var pending = directory.List().FirstOrDefault(member => member.Id == id && member.Pending);
        if (pending == null) return NotFound();
        if (!invitations.Enabled)
            return Problem(statusCode: 409, detail: "Email delivery is unavailable. Share the sign-in link instead.");
        return await Send(pending.Email, pending.Role, id, token);
    }

    private async Task<ActionResult<AdminMember[]>> Send(string email, string role, string? id, CancellationToken token)
    {
        try { await invitations.Send(email, role, token); }
        catch (Exception ex) when (ex is SmtpException || ex is OperationCanceledException && !token.IsCancellationRequested)
        {
            return Problem(statusCode: 503, detail: "We couldn’t send this invitation. Try again.");
        }
        await directory.Invite(email, role, id);
        return directory.List();
    }

    [HttpDelete("admins/{id}")]
    public async Task<ActionResult<AdminMember[]>> Remove(string id)
    {
        if (directory.Me.Role != "Owner") return Forbid();
        await directory.Remove(id);
        return directory.List();
    }
}
