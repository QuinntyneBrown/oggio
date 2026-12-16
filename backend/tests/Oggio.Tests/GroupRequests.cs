using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Tests;

internal static class GroupRequests
{
    // A write only acknowledges the next group. Read back the same view a reload will use.
    internal static async Task<Journey> ReadSaved(this HttpResponseMessage response, HttpClient browser)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reply = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("next", Assert.Single(reply.EnumerateObject()).Name);
        var state = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Equal(reply.GetProperty("next").GetString(), state.Next);
        return state;
    }
}
