using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/carousels/suggestions")]
public sealed class AdminSuggestionsController(AdminSuggestions suggestions, SuggestionLimits limits)
    : ControllerBase
{
    [HttpGet]
    public Task<SuggestionList> List(CancellationToken token) => suggestions.List(token);

    [HttpGet("{id:guid}")]
    public Task<SuggestedCarousel> Read(Guid id, CancellationToken token) => suggestions.Read(id, token);

    // Its own request: the page does not wait on the model.
    [HttpPost]
    public async Task<ActionResult<Suggested>> Suggest(CancellationToken token)
    {
        if (limits.Enter(User.FindFirstValue(ClaimTypes.NameIdentifier)!, "carousels", 1) is { } wait)
        {
            Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return Problem(statusCode: 429, detail: "Suggest carousels can be used once a minute.");
        }
        try { return await suggestions.Suggest(token); }
        catch (SuggestionsUnavailableException)
        {
            return Problem(statusCode: 503,
                detail: "Suggestions aren’t available right now. Everything else works.");
        }
    }

    [HttpPost("{id:guid}/dismiss")]
    public Task<SuggestionList> Dismiss(Guid id, CancellationToken token) => suggestions.Dismiss(id, token);

    [HttpPost("{id:guid}/restore")]
    public Task<SuggestionList> Restore(Guid id, CancellationToken token) => suggestions.Restore(id, token);

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult<CarouselDetail>> Accept(Guid id, CarouselDraft draft, CancellationToken token)
    {
        var detail = await suggestions.Accept(id, draft, token);
        return CreatedAtAction(nameof(AdminCarouselsController.Read), "AdminCarousels", new { id = detail.Id }, detail);
    }
}
