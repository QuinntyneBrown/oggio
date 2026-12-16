using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;

namespace Oggio.Api.Controllers;

/// <summary>L2-188: this browser's Web Push subscription. The account and session come from the cookie alone.</summary>
[ApiController]
[Route("api/account/push-subscription")]
public sealed class PushController(AccountStore accounts) : ControllerBase
{
    private SignedIn Caller => AccountSession.Current(HttpContext) ?? throw new UnauthorizedAccessException();

    [HttpPut]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Save([FromBody] JsonElement body, CancellationToken token)
    {
        var caller = Caller;
        if (!Only(body, "endpoint", "keys") || !body.TryGetProperty("keys", out var keys) || !Only(keys, "p256dh", "auth"))
            return Refused();
        return await accounts.SavePush(caller.Session, Text(body, "endpoint"), Text(keys, "p256dh"), Text(keys, "auth"), token)
            ? NoContent()
            : Refused();
    }

    [HttpDelete]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Delete([FromBody] JsonElement body, CancellationToken token)
    {
        var caller = Caller;
        if (!Only(body, "endpoint") || Text(body, "endpoint") is not { Length: > 0 and <= 512 } endpoint) return Refused();
        await accounts.DeletePush(caller.Account, endpoint, token);
        return NoContent();
    }

    private static bool Only(JsonElement value, params string[] names) =>
        value.ValueKind == JsonValueKind.Object && value.EnumerateObject().All(field => names.Contains(field.Name));

    private static string Text(JsonElement value, string name) =>
        value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString()! : "";

    private ObjectResult Refused() => Problem(statusCode: 400, detail: "Invalid push subscription.");
}
