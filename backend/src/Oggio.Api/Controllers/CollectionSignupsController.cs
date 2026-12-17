using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Email;

namespace Oggio.Api.Controllers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionSignup(string? Email);

/// <summary>Signing up for a published collection's emails and confirming it, for anyone (L2-335).</summary>
[ApiController, Route("api/collections/{slug}")]
public sealed class CollectionSignupsController(CollectionSignups signups) : ControllerBase
{
    [HttpPost("signups"), RequestSizeLimit(1024)]
    public async Task<IActionResult> SignUp(string slug, CollectionSignup signup, CancellationToken token) =>
        await signups.SignUp(slug, signup.Email, token) switch
        {
            SignupAnswer.Accepted => Accepted(),
            SignupAnswer.BadAddress => Problem(statusCode: 400, detail: "That email doesn’t look quite right."),
            _ => NotFound()
        };

    [HttpGet("confirm")]
    public Task<ConfirmState> Details(string slug, [FromQuery(Name = "t")] string? link, CancellationToken token) =>
        signups.Details(slug, link, token);

    [HttpPost("confirm"), RequestSizeLimit(1024)]
    public Task<ConfirmState> Confirm(string slug, [FromQuery(Name = "t")] string? link, CancellationToken token) =>
        signups.Confirm(slug, link, token);
}
