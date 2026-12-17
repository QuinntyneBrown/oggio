using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Oggio.Api.Accounts;
using Oggio.Api.Share;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>L2-286 to L2-288: what a signed-in family shares and with whom. While sharing is off every address but the first answers 404.</summary>
[ApiController]
[Route("api/share")]
public sealed class ShareController(ShareContacts contacts, ShareEvents events, ShareQueue queue, ShareSettings settings) : ControllerBase, IAsyncActionFilter
{
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerOptions.Strict) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private Guid SignedIn => AccountSession.Current(HttpContext)?.Account ?? throw new UnauthorizedAccessException();

    [NonAction]
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!settings.Available && context.ActionDescriptor is not Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor { ActionName: nameof(Available) })
            context.Result = Problem(statusCode: 404);
        else await next();
    }

    /// <summary>Says whether to offer Share. A visitor needs no account to ask, and "no" is an answer, not an error.</summary>
    [HttpGet]
    public IActionResult Available() => Ok(new { settings.Available });

    [HttpGet("{kind:regex(^(event|film)$)}/{id}")]
    public async Task<IActionResult> Event(string kind, string id, CancellationToken token)
    {
        _ = SignedIn;
        var found = await events.Find(kind, id, token);
        return found.Event is not { } item ? Problem(statusCode: 410, detail: found.Problem)
            : Ok(new { item.Kind, item.Id, item.Title, item.When, item.Where, item.FactLabel, item.Fact, item.Image, HasLink = item.Link != null });
    }

    /// <summary>L2-288: queues one email for each person. The key makes a repeat safe.</summary>
    [HttpPost]
    public async Task<IActionResult> Send([FromBody] JsonElement body, [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken token)
    {
        var account = SignedIn;
        if (!Guid.TryParse(key, out var unique) || Read(body) is not { } request) return Refused();
        return await Saved(async () =>
        {
            // Once asked, it finishes even if the visitor leaves the page.
            var outcome = await queue.Add(account, BrowserSession.Hash(unique.ToString()), request, CancellationToken.None);
            if (outcome.Gone != null) return Problem(statusCode: 410, detail: outcome.Gone);
            if (outcome.Stopped is { } people)
                return Problem(statusCode: 409, detail: string.Join(" and ", people.Select(x => x.Name)) +
                    (people.Count == 1 ? " doesn’t" : " don’t") + " want these emails",
                    extensions: new Dictionary<string, object?> { ["stopped"] = people.Select(x => x.Email) });
            if (outcome.Wait is not { } wait) return Accepted();
            Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return Problem(statusCode: 429, detail: "You’ve shared a lot today. Try again tomorrow.");
        });
    }

    private static ShareRequest? Read(JsonElement body)
    {
        try
        {
            var request = body.Deserialize<ShareRequest>(Strict);
            return request is { Kind: ShareEvents.Event or ShareEvents.Film } && request.People.All(x => x != null) ? request : null;
        }
        catch (JsonException) { return null; }
    }

    [HttpGet("people")]
    public async Task<IActionResult> People(CancellationToken token) => Ok(await contacts.Read(SignedIn, token));

    [HttpPut("family/{member}")]
    public async Task<IActionResult> SaveFamily(string member, [FromBody] JsonElement body, CancellationToken token)
    {
        var account = SignedIn;
        if (Fields(body, "email") is not [var email]) return Refused();
        return await Saved(async () => Ok(await contacts.SaveFamily(account, member, email, token)));
    }

    [HttpPost("people")]
    public Task<IActionResult> Add([FromBody] JsonElement body, CancellationToken token) => SavePerson(null, body, token);

    [HttpPut("people/{id:guid}")]
    public Task<IActionResult> Change(Guid id, [FromBody] JsonElement body, CancellationToken token) => SavePerson(id, body, token);

    [HttpDelete("people/{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken token) =>
        await contacts.RemovePerson(SignedIn, id, token) ? NoContent() : Problem(statusCode: 404);

    private async Task<IActionResult> SavePerson(Guid? id, JsonElement body, CancellationToken token)
    {
        var account = SignedIn;
        if (Fields(body, "name", "email") is not [var name, var email]) return Refused();
        return await Saved(async () => Ok(await contacts.SavePerson(account, id, name, email, token)));
    }

    private async Task<IActionResult> Saved(Func<Task<IActionResult>> save)
    {
        try { return await save(); }
        catch (InvalidAnswers error)
        {
            return Problem(statusCode: 400, detail: error.Message,
                extensions: new Dictionary<string, object?> { ["errors"] = error.Errors });
        }
    }

    /// <summary>The named fields, in order, when the body holds exactly those once each and all are text.</summary>
    private static string[]? Fields(JsonElement body, params string[] names)
    {
        if (body.ValueKind != JsonValueKind.Object) return null;
        var found = new Dictionary<string, string>();
        foreach (var field in body.EnumerateObject())
            if (!names.Contains(field.Name) || field.Value.ValueKind != JsonValueKind.String ||
                !found.TryAdd(field.Name, field.Value.GetString()!)) return null;
        return found.Count == names.Length ? [.. names.Select(x => found[x])] : null;
    }

    private ObjectResult Refused() => Problem(statusCode: 400, detail: "Check your answer.");
}
