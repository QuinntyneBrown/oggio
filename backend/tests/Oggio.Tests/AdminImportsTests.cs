// Acceptance Test
// Traces to: L2-265, L2-266
// Description: Only admitted staff read the import guidance, and only owners may publish live.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Api.Admin;
using Site = Oggio.Tests.AdminApiTests.Site;

namespace Oggio.Tests;

public class AdminImportsTests
{
    private const string Options = "/api/admin/jobs/imports/options";
    private const string Template = "/api/admin/jobs/imports/template";

    // L2-265, L2-266: only staff read the guidance, and only owners may publish live.
    [Fact]
    public async Task GuidanceNeedsAdmissionAndTheTemplateIsAValidFile()
    {
        await using var site = new Site();
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Options)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Template)).StatusCode);

        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        var options = await owner.GetFromJsonAsync<JsonElement>(Options);
        Assert.True(options.GetProperty("live").GetBoolean());
        Assert.Equal(ImportFormat.Fields.Length, options.GetProperty("fields").GetArrayLength());

        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        using var editor = site.Browser();
        await site.SignIn(editor, "editor@example.org");
        Assert.False((await editor.GetFromJsonAsync<JsonElement>(Options)).GetProperty("live").GetBoolean());

        var response = await owner.GetAsync(Template);
        Assert.Equal(ImportFormat.TemplateName, response.Content.Headers.ContentDisposition?.FileName);
        var example = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync()).RootElement[0];
        var names = example.EnumerateObject().Select(property => property.Name);
        Assert.Equal(ImportFormat.Fields.Select(field => field.Name).Order(), names.Order());
    }
}
