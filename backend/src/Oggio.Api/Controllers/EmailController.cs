using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;
using Oggio.Api.Email;
using Oggio.Api.Push;
using Oggio.Api.Share;

namespace Oggio.Api.Controllers;

[ApiController]
public sealed class EmailController(AccountStore accounts, EmailPreferences preferences, UnsubscribeTokens tokens,
    ShareStops stops, ShareContacts contacts, CollectionTokens collectionTokens, CollectionSignups subscriptions, IConfiguration config) : ControllerBase
{
    private Guid SignedIn => AccountSession.Current(HttpContext)?.Account ?? throw new UnauthorizedAccessException();

    [HttpGet("api/account/preferences")]
    public async Task<IActionResult> Get(CancellationToken token)
    {
        if (await accounts.Find(SignedIn, token) is not { } account) throw new UnauthorizedAccessException();
        return Ok(new
        {
            emailPick = account.EmailPick, emailTime = account.EmailTime,
            weeklyLookAhead = account.WeeklyLookAhead,
        });
    }

    /// <summary>What this deployment can deliver, so the page offers only what would arrive.</summary>
    [HttpGet("api/account/delivery")]
    public IActionResult Delivery() => SignedIn == Guid.Empty ? Problem(statusCode: 401) :
        Ok(new { email = preferences.Available, pushKey = VapidKeys.From(config)?.PublicKey });

    /// <summary>The account comes from the session alone. A body with anything unexpected saves nothing.</summary>
    [HttpPatch("api/account/preferences")]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Change([FromBody] JsonElement body, CancellationToken token)
    {
        var account = SignedIn;
        bool? emailPick = null, weekly = null;
        string? time = null;
        var seen = new HashSet<string>();
        if (body.ValueKind != JsonValueKind.Object) return Refused();
        foreach (var field in body.EnumerateObject())
        {
            var flag = field.Value.ValueKind is JsonValueKind.True or JsonValueKind.False;
            if (!seen.Add(field.Name)) return Refused();
            if (field.Name == "emailPick" && flag) emailPick = field.Value.GetBoolean();
            else if (field.Name == "weeklyLookAhead" && flag) weekly = field.Value.GetBoolean();
            else if (field.Name == "emailTime" && field.Value.ValueKind == JsonValueKind.String &&
                EmailPreferences.Times.Contains(field.Value.GetString())) time = field.Value.GetString();
            else return Refused();
        }
        if (seen.Count == 0) return Refused();
        await preferences.Save(account, emailPick, time, weekly, token);
        return NoContent();
    }

    /// <summary>What the confirm page shows. It changes nothing, so a mail scanner is harmless.</summary>
    [HttpGet("api/unsubscribe")]
    public async Task<IActionResult> Details([FromQuery(Name = "t")] string? link, CancellationToken token)
    {
        // L2-290: these name a sender, or everyone, and never the address they went to.
        if (stops.Read(link) is { } stop)
        {
            if (stop.Account == Guid.Empty) return Ok(new { kind = "share-all" });
            return await contacts.Sender(stop.Account, token) is { } sender ? Ok(new { kind = "share", name = sender }) : Problem(statusCode: 404);
        }
        // L2-338: a collection's link names the collection and never the address.
        if (collectionTokens.ReadStop(link) is { } subscription)
            return await subscriptions.Stopping(subscription, token) is { } found
                ? Ok(new { kind = "collection", name = found.Name, slug = found.Slug }) : Problem(statusCode: 404);
        if (tokens.Read(link) is not { } named || await accounts.Find(named.Account, token) is not { } account)
            return Problem(statusCode: 404);
        return Ok(new { kind = named.Kind, email = account.Email });
    }

    /// <summary>
    /// L2-192: one-click unsubscribe (RFC 8058) and the page's button. A mail app has no session and
    /// sends no origin, so the signed link alone is the authority.
    /// </summary>
    [HttpPost("unsubscribe")]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Stop([FromQuery(Name = "t")] string? link, CancellationToken token)
    {
        if (stops.Read(link) is { } stop)
        {
            await stops.Save(stop, token);
            return Ok();
        }
        if (collectionTokens.ReadStop(link) is { } subscription)
        {
            await subscriptions.Stop(subscription, token);
            return Ok();
        }
        if (tokens.Read(link) is not { } named) return Problem(statusCode: 404);
        await preferences.Stop(named.Account, named.Kind, token);
        return Ok();
    }

    private ObjectResult Refused() => Problem(statusCode: 400, detail: "Check your choice.");
}
