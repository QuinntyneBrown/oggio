using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Share;

namespace Oggio.Api.Controllers;

[ApiController, Route("api/event-pages")]
public sealed class EventSenderController : ControllerBase
{
    [HttpGet("{slug}/sender")]
    public IActionResult Sender(string slug, [FromQuery] string token,
        [FromServices] Microsoft.AspNetCore.DataProtection.IDataProtectionProvider provider)
    {
        Response.Headers.CacheControl = "private, no-store";
        var name = EventSender.Read(provider, "https://oggio.ca/e/" + slug, token);
        return name == null ? NoContent() : Ok(new { name });
    }
}
