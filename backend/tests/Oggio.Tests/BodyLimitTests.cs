// Acceptance Test
// Traces to: L2-093, L2-116, L2-230, L2-327
// Description: Refuse API bodies over 16 KiB, declared or streamed, before anything is saved, while the two Admin photo uploads keep their own larger limit.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using SkiaSharp;
namespace Oggio.Tests;

public class BodyLimitTests
{
    private const int Limit = 16 * 1024;

    /// <summary>A valid answer, padded with whitespace to an exact size.</summary>
    private static ByteArrayContent Answer(int size)
    {
        var body = Encoding.UTF8.GetBytes("""{"name":"Ada","home":"solo"}""".PadRight(size));
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }

    /// <summary>Sent without a length, so the server can only count what it reads.</summary>
    private sealed class Streamed(int size) : HttpContent
    {
        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes("""{"name":"Ada","home":"solo" """));
            await stream.WriteAsync(Encoding.UTF8.GetBytes(new string(' ', size)));
            await stream.WriteAsync(Encoding.UTF8.GetBytes("}"));
        }
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
    }

    private static async Task<(FamilyHost host, HttpClient browser)> Family()
    {
        var host = new FamilyHost();
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        return (host, browser);
    }

    [Fact]
    public async Task AcceptsABodyAtTheLimitAndRefusesOneByteMore()
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        Assert.Equal(HttpStatusCode.OK, (await browser.PutAsync("/api/steps/about", Answer(Limit))).StatusCode);
        var over = await browser.PutAsync("/api/steps/about", Answer(Limit + 1));
        Assert.Equal(HttpStatusCode.BadRequest, over.StatusCode);
        Assert.Equal("application/problem+json", over.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task RefusesLargeBodiesOnEveryWriteBeforeAnythingIsSaved()
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        foreach (var key in new[] { "about", "partner", "children", "faith", "location", "driving", "commitments" })
        {
            var failed = await browser.PutAsync("/api/steps/" + key, Answer(Limit + 1));
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
            Assert.Contains("The request is too large.", await failed.Content.ReadAsStringAsync());
        }
        Assert.Empty(host.Store.Families.Values.Single().Answers);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PutAsync("/api/steps/name", Answer(Limit * 4))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PostAsync("/api/commitments", Answer(Limit * 4))).StatusCode);
        var state = await browser.GetFromJsonAsync<Oggio.Domain.Journey>("/api/household");
        Assert.Equal("about", state!.Next);
        Assert.Empty(await browser.GetFromJsonAsync<System.Text.Json.JsonElement[]>("/api/commitments") ?? []);
    }

    [Fact]
    public async Task CountsAStreamedBodyThatDeclaresNoLength()
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        var small = new Streamed(100);
        small.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        Assert.Equal(HttpStatusCode.OK, (await browser.PutAsync("/api/steps/about", small)).StatusCode);
        var large = new Streamed(Limit * 3);
        large.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsync("/api/steps/faith", large)).StatusCode);
        var state = await browser.GetFromJsonAsync<Oggio.Domain.Journey>("/api/household");
        Assert.Equal("faith", state!.Next);
    }

    private static byte[] BigPhoto()
    {
        using var bitmap = new SKBitmap(1600, 900);
        var random = new Random(7);
        for (var x = 0; x < 1600; x += 2)
            for (var y = 0; y < 900; y += 2)
                bitmap.SetPixel(x, y, new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)));
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 80);
        return encoded.ToArray();
    }

    [Fact]
    public async Task ACollectionsHeroMayExceedTheLimitButNothingBesideItMay()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        const string heroes = "/api/admin/collections/heroes";
        var photo = AdminApiTests.Picture(3200, 2400, SKEncodedImageFormat.Jpeg);
        Assert.True(photo.Length > Limit, $"the test photo is {photo.Length} bytes");
        MultipartFormDataContent Form() => AdminApiTests.Form(photo);

        Assert.Equal(HttpStatusCode.OK, (await browser.PostAsync(heroes, Form())).StatusCode);
        var json = new ByteArrayContent(photo);
        json.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PostAsync(heroes, json)).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PutAsync(heroes, Form())).StatusCode);
        foreach (var path in new[] { "/api/admin/collections", heroes + "/more", $"/api/admin/collections/{Guid.NewGuid()}" })
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PostAsync(path, Form())).StatusCode);
    }

    [Fact]
    public async Task OnlyTheMultipartPhotoUploadMayExceedTheLimit()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        const string gallery = "/api/admin/events/charlie-brown-christmas/images";
        var photo = BigPhoto();
        Assert.True(photo.Length > Limit * 4, $"the test photo is {photo.Length} bytes");

        using var form = new MultipartFormDataContent { { new ByteArrayContent(photo), "file", "test.jpg" } };
        var accepted = await browser.PostAsync(gallery, form);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        // The same large body as JSON, or to any other route, is refused.
        var json = new ByteArrayContent(photo);
        json.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PostAsync(gallery, json)).StatusCode);
        var other = new ByteArrayContent(photo);
        other.Headers.ContentType = new MediaTypeHeaderValue("multipart/form-data");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PostAsync("/api/admin/admins", other)).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await browser.PutAsync(gallery + "/abc/alt", Answer(Limit * 2))).StatusCode);

        // The existing per-file rule still holds above 8 MiB.
        using var huge = new MultipartFormDataContent { { new ByteArrayContent([.. photo, .. new byte[8 * 1024 * 1024]]), "file", "test.jpg" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync(gallery, huge)).StatusCode);
    }
}
