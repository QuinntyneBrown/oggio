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
        var existing = BrowserSession.Current(HttpContext);
        // A revoked key lent to another browser no longer resolves to a household.
        if (existing is null && Request.Cookies[BrowserSession.Cookie] is { Length: 64 }) return Expired();
        Session session;
        try
        {
            session = await bus.Send(new OpenHousehold(existing, BrowserSession.Hash(raw),
                () => limiter.TrySpend(CreationLimiter.Address(HttpContext))), token);
        }
        catch (UnauthorizedAccessException) { return Expired(); }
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
    public async Task<ActionResult<Journey>> Get(CancellationToken token)
    {
        try { return Ok(await bus.Send(new GetHousehold(HttpContext.Require()), token)); }
        catch (UnauthorizedAccessException) { return Expired(); }
    }

    private ActionResult Expired()
    {
        // Drop a stale cookie on restore so a later deliberate start can create a new family.
        if (Request.Cookies.ContainsKey(BrowserSession.Cookie)) ExpireCookie();
        return Problem(statusCode: 401);
    }

    private void ExpireCookie() =>
        Response.Cookies.Delete(BrowserSession.Cookie, new CookieOptions { Secure = true, Path = "/" });

    [HttpPost("location")]
    public async Task<IActionResult> Preview([FromBody] string[] values, CancellationToken token) =>
        Ok(new { placeName = await bus.Send(new PreviewLocation(HttpContext.Require(), values), token) });

    [HttpPut("steps/{key}")]
    public async Task<ActionResult<Journey>> SaveStep(string key, [FromBody] JsonElement answer, CancellationToken token,
        [FromQuery] bool returnToHousehold = false)
    {
        var id = HttpContext.Require();
        if ((returnToHousehold || key is "partner" or "children" or "faith" or "location" or "driving" or "commitments") && answer.ValueKind == JsonValueKind.Object)
        {
            try { return Ok(await bus.Send(new EditGroup(id, GroupBody.Read(key, answer), Setup: !returnToHousehold), token)); }
            catch (InvalidAnswers error)
            {
                return Problem(statusCode: 400, detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["errors"] = error.Errors });
            }
        }
        // Older setup screens still submit one answer at a time.
        string[] values;
        if (key == "about" && GroupBody.Read(key, answer) is HouseholdEdit.About about)
            values = [about.Name ?? "", about.Home ?? ""];
        else if (GroupBody.Strings(answer) is { } items) values = items;
        else throw new ArgumentException("Check your answer.");
        return Ok(await bus.Send(new SaveStep(id, key, values, returnToHousehold), token));
    }

    [HttpPost("household/records")]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Record([FromBody] JsonElement body, CancellationToken token)
    {
        var id = HttpContext.Require();
        // Reject extra and duplicate fields, including names or contact details.
        if (body.ValueKind != JsonValueKind.Object || body.EnumerateObject().ToArray() is not [var field]
            || field.Value.ValueKind != JsonValueKind.String)
            throw new ArgumentException("Check your answer.");
        // JsonElement decodes escaped characters lazily, including the field name.
        string name;
        string? value;
        try { (name, value) = (field.Name, field.Value.GetString()); }
        catch (InvalidOperationException) { throw new ArgumentException("Check your answer."); }
        var choice = name switch
        {
            "listingId" when value is { Length: 64 } && value.All(char.IsAsciiHexDigitUpper)
                => new RecordChoice(id, ListingId: value),
            "date" when DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var date) => new RecordChoice(id, Date: date),
            _ => throw new ArgumentException("Check your answer.")
        };
        await bus.Send(choice, token);
        return NoContent();
    }

    [HttpDelete("household")]
    public async Task<IActionResult> Delete(CancellationToken token)
    {
        var id = HttpContext.Require();
        Task Erase(CancellationToken ct) => bus.Send(new DeleteHousehold(id), ct);
        // The account tables are read only once accounts are switched on.
        if (HttpContext.RequestServices.GetRequiredService<GoogleSignIn>().Configured)
            await HttpContext.RequestServices.GetRequiredService<AccountStore>().Forget(id, Erase, token);
        else await Erase(token);
        ExpireCookie();
        return NoContent();
    }
}
