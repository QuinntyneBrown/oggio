using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/collections")]
public sealed class AdminCollectionsController(AdminCollections collections) : ControllerBase
{
    [HttpGet]
    public Task<CollectionList> List(CancellationToken token) => collections.List(token);

    [HttpGet("{id:guid}")]
    public Task<CollectionRow> Read(Guid id, CancellationToken token) => collections.Read(id, token);

    [HttpPost]
    public async Task<ActionResult<CollectionRow>> Create(NewCollection request, CancellationToken token)
    {
        try
        {
            var made = await collections.Create(request.Name, token);
            return CreatedAtAction(nameof(Read), new { id = made.Id }, made);
        }
        catch (TakenSlugException taken) { return Problem(statusCode: 409, detail: taken.Message); }
    }
}
