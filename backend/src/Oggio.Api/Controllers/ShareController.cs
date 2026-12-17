using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Oggio.Api.Accounts;
using Oggio.Api.Share;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>L2-286, L2-287: who a signed-in family shares with. Every address answers 404 while sharing is off.</summary>
[ApiController]
[Route("api/share")]
public sealed class ShareController(ShareContacts contacts, ShareSettings settings) : ControllerBase, IAsyncActionFilter
{
    private Guid SignedIn => AccountSession.Current(HttpContext)?.Account ?? throw new UnauthorizedAccessException();

    [NonAction]
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!settings.Available) context.Result = Problem(statusCode: 404);
        else await next();
    }

    /// <summary>Says whether to offer Share. A visitor needs no account to ask.</summary>
    [HttpGet]
    public IActionResult Available() => NoContent();

    [HttpGet("people")]
    public async Task<IActionResult> People(CancellationToken token) => Ok(await contacts.Read(SignedIn, token));

    [HttpPut("family/{member}")]
    public async Task<IActionResult> SaveFamily(string member, [FromBody] JsonElement body, CancellationToken token)
    {
        var account = SignedIn;
        if (Fields(body, "email") is not [var email]) return Refused();
        return await Saved(async () => await contacts.SaveFamily(account, member, email, token));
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
        return await Saved(async () => await contacts.SavePerson(account, id, name, email, token));
    }

    private async Task<IActionResult> Saved(Func<Task<object>> save)
    {
        try { return Ok(await save()); }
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
