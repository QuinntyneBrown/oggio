using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Admin;

namespace Oggio.Api.Controllers;

// L2-265, L2-266: the guidance behind Sources, Import events. Editors may import drafts only.
[ApiController, Authorize, AdminWrites, Route("api/admin/jobs/imports")]
public sealed class AdminImportsController(AdminDirectory directory) : ControllerBase
{
    [HttpGet("options")]
    public IActionResult Options() => Ok(new
    {
        live = directory.Me.Role == "Owner",
        fields = ImportFormat.Fields,
        example = ImportFormat.Example
    });

    [HttpGet("template")]
    public IActionResult Template() =>
        File(Encoding.UTF8.GetBytes(ImportFormat.Example), "application/json", ImportFormat.TemplateName);
}
