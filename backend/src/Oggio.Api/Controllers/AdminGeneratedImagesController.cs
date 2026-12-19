using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

/// <summary>Pictures an admin asks Nano Banana for (L2-366). Each is a draft until it is used.</summary>
[ApiController, Authorize, AdminWrites, Route("api/admin/generated-images")]
public sealed class AdminGeneratedImagesController(GeneratedImages images) : ControllerBase
{
    /// <summary><c>Count</c> is how many pictures to make: two when it is left out, or one (L2-410).</summary>
    public record Asked(string? Kind, string? Prompt, int? Count = null);
    public record Instructed(string? Instruction);

    [HttpPost]
    public Task<ActionResult<GeneratedOptions>> Generate(Asked request, CancellationToken token) =>
        Answer(this, () => images.Generate(request.Kind, request.Prompt, request.Count ?? 2, token));

    [HttpPost("{id:guid}/change")]
    public Task<ActionResult<GeneratedOption>> Change(Guid id, Instructed request, CancellationToken token) =>
        Answer(this, () => images.Change(id, request.Instruction, token));

    internal static async Task<ActionResult<T>> Answer<T>(ControllerBase controller, Func<Task<T>> work)
    {
        try { return await work(); }
        catch (GenerationProblemException problem)
        {
            if (problem.Wait is { } wait)
                controller.Response.Headers.RetryAfter =
                    Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return controller.Problem(statusCode: problem.Status, detail: problem.Message);
        }
    }
}
