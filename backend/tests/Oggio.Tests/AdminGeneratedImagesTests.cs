// Acceptance Test
// Traces to: L2-363, L2-364, L2-365, L2-366, L2-367, L2-369, L2-410
// Description: An admin generates two pictures, changes one, and adds it to an event or uses it as a hero.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;
using SkiaSharp;

namespace Oggio.Tests;

public sealed class AdminGeneratedImagesTests : IAsyncLifetime
{
    private const string Generate = "/api/admin/generated-images";
    private const string Key = "test-gemini-key";
    private const string Sentence = "Families watching a swimming lesson at an indoor pool.";
    private readonly Gemini gemini = new();
    private readonly AdminApiTests.Site site;
    private HttpClient admin = null!;

    public AdminGeneratedImagesTests() => site = Site(Key);

    private AdminApiTests.Site Site(string? key) => new(extend: builder => builder
        .UseSetting("Collections:Enabled", "true").UseSetting("Images:Gemini:ApiKey", key ?? "")
        .ConfigureServices(services => services.AddKeyedSingleton("images", (_, _) => new HttpClient(gemini))));

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    /// <summary>Answers as Gemini does: one picture and one sentence for each request.</summary>
    private sealed class Gemini : HttpMessageHandler
    {
        public List<(string Model, JsonNode Body, string? Key)> Calls { get; } = [];
        public Func<int, HttpResponseMessage?>? Instead { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var model = request.RequestUri!.AbsolutePath.Split('/')[^1].Split(':')[0];
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(token))!;
            int call;
            lock (Calls)
            {
                Calls.Add((model, body, request.Headers.TryGetValues("x-goog-api-key", out var keys) ? keys.Single() : null));
                call = Calls.Count;
            }
            Assert.Equal("generativelanguage.googleapis.com", request.RequestUri.Host);
            if (Instead?.Invoke(call) is { } other) return other;
            var hero = model == "gemini-3-pro-image-preview";
            return Answer(hero ? AdminApiTests.Picture(3168, 1344, SKEncodedImageFormat.Jpeg) : AdminApiTests.Picture(1184, 864), Sentence);
        }

        public static HttpResponseMessage Answer(byte[]? picture, string? text)
        {
            var parts = new JsonArray();
            if (picture != null) parts.Add(new JsonObject { ["inlineData"] = new JsonObject { ["mimeType"] = "image/png", ["data"] = Convert.ToBase64String(picture) } });
            if (text != null) parts.Add(new JsonObject { ["text"] = text });
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new JsonObject { ["candidates"] = new JsonArray(new JsonObject { ["content"] = new JsonObject { ["parts"] = parts } }) })
            };
        }
    }

    private async Task<JsonElement[]> Options(string kind = "event", string prompt = "Families at a pool")
    {
        var response = await admin.PostAsJsonAsync(Generate, new { kind, prompt });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("options").EnumerateArray()];
    }

    private static string Id(JsonElement option) => option.GetProperty("id").GetString()!;

    [Fact]
    public async Task SelectedGenerationBelongsToThePrivateManualDraft()
    {
        var id = Id((await Options())[0]);
        var url = "/api/admin/manual-events/" + Guid.NewGuid();
        var add = url + "/generated/" + id;
        var response = (await admin.PostAsync(add, null)).EnsureSuccessStatusCode();
        var image = (await response.Content.ReadFromJsonAsync<EventImage>())!;
        Assert.Equal("generated", image.Origin);
        Assert.Equal("Families at a pool", image.Prompt);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(image.Src)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync(add, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/photos/" + id)).StatusCode);
        var edit = new { fields = new { title = "New event" }, photos = new[] { new { id, alt = "Edited alt" } }, coverId = id };
        (await admin.PutAsJsonAsync(url, edit)).EnsureSuccessStatusCode();
        Assert.Contains("Edited alt", await admin.GetStringAsync(url));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/manual-events/" + Guid.NewGuid(), edit)).StatusCode);
    }

    private async Task<string> Gallery()
    {
        var events = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/events")).GetProperty("events").EnumerateArray();
        return $"/api/admin/events/{events.First(x => x.GetProperty("title").GetString() == "Swimming").GetProperty("id").GetString()}/images";
    }

    private async Task<string> Detail(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString()!;

    private async Task<int> Stored()
    {
        await using var scope = site.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminPhotos.CountAsync();
    }

    [Fact]
    public async Task The_session_says_whether_generation_is_set_up()
    {
        Assert.True((await admin.GetFromJsonAsync<JsonElement>("/api/admin/session")).GetProperty("imageGeneration").GetBoolean());

        await using var bare = Site(null);
        using var other = bare.Browser();
        await bare.SignIn(other, "owner@example.org");
        Assert.False((await other.GetFromJsonAsync<JsonElement>("/api/admin/session")).GetProperty("imageGeneration").GetBoolean());
        var refused = await other.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        Assert.Equal("Image generation isn’t set up.", await Detail(refused));
        Assert.Empty(gemini.Calls);
    }

    [Fact]
    public async Task An_event_gets_two_options_from_the_flash_model_with_the_rules_added()
    {
        var options = await Options();

        Assert.Equal(2, options.Length);
        Assert.Equal(2, gemini.Calls.Count);
        Assert.All(gemini.Calls, call =>
        {
            Assert.Equal("gemini-2.5-flash-image", call.Model);
            Assert.Equal(Key, call.Key);
            var prompt = call.Body["contents"]![0]!["parts"]![0]!["text"]!.GetValue<string>();
            Assert.StartsWith("Families at a pool ", prompt);
            Assert.Contains("Do not show identifiable real people", prompt);
            Assert.Contains("Landscape, 4:3.", prompt);
            Assert.Contains("alt text under 140 characters", prompt);
            Assert.Equal("4:3", call.Body["generationConfig"]!["imageConfig"]!["aspectRatio"]!.GetValue<string>());
        });
        Assert.All(options, option =>
        {
            Assert.Equal(Sentence, option.GetProperty("alt").GetString());
            Assert.Equal("/api/admin/photos/" + Id(option), option.GetProperty("src").GetString());
        });
        var picture = await admin.GetAsync(options[0].GetProperty("src").GetString());
        Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
        using var decoded = SKBitmap.Decode(await picture.Content.ReadAsByteArrayAsync());
        Assert.Equal((1184, 864), (decoded.Width, decoded.Height));
    }

    [Fact]
    public async Task A_draft_is_only_its_makers()
    {
        var option = (await Options())[0];
        using var editor = site.Browser();
        await admin.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        await site.SignIn(editor, "editor@example.org");

        Assert.Equal(HttpStatusCode.NotFound, (await editor.GetAsync(option.GetProperty("src").GetString())).StatusCode);
        var used = await editor.PostAsJsonAsync(await Gallery() + "/generated", new { imageId = Id(option) });
        Assert.Equal(HttpStatusCode.Conflict, used.StatusCode);
        Assert.Equal("These options have expired. Generate again.", await Detail(used));
    }

    [Fact]
    public async Task The_picked_option_joins_the_event_with_where_it_came_from()
    {
        var options = await Options(prompt: "  Families at a pool ");
        var gallery = await Gallery();

        var response = await admin.PostAsJsonAsync(gallery + "/generated", new { imageId = Id(options[1]) });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<AdminEvent>())!;
        var image = Assert.Single(item.Images);
        Assert.Equal(Id(options[1]), image.Id);
        Assert.Equal(Sentence, image.Alt);
        Assert.Equal("generated", image.Origin);
        Assert.Equal("gemini-2.5-flash-image", image.Model);
        Assert.Equal("Families at a pool", image.Prompt);
        Assert.Equal(64, image.Hash!.Length);
        Assert.Equal("Test Editor", image.UploadedBy);
        Assert.Equal("1184 × 864", image.Dims);
        // With alt text and no cover yet, it is the cover (L2-364 criterion 3).
        Assert.Equal(image.Id, item.CoverId);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(image.Src)).StatusCode);
        // It is used once.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(gallery + "/generated", new { imageId = image.Id })).StatusCode);
    }

    [Fact]
    public async Task A_sentence_that_does_not_fit_leaves_the_alt_text_empty()
    {
        gemini.Instead = _ => Gemini.Answer(AdminApiTests.Picture(1184, 864), new string('a', 141));
        var option = (await Options())[0];
        Assert.Equal("", option.GetProperty("alt").GetString());

        var item = (await (await admin.PostAsJsonAsync(await Gallery() + "/generated", new { imageId = Id(option) })).Content.ReadFromJsonAsync<AdminEvent>())!;
        Assert.Equal("", item.Images[0].Alt);
        Assert.Null(item.CoverId);
    }

    [Fact]
    public async Task One_picture_is_asked_for_with_a_count_of_one_and_counts_once()
    {
        for (var asked = 1; asked <= 3; asked++)
        {
            var response = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "Families at a pool", count = 1 });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("options").EnumerateArray());
            // One request to the model for each press, not two.
            Assert.Equal(asked, gemini.Calls.Count);
        }
        var over = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "Families at a pool", count = 1 });
        Assert.Equal(HttpStatusCode.TooManyRequests, over.StatusCode);
        Assert.Equal(3, gemini.Calls.Count);
    }

    [Theory]
    [InlineData(0), InlineData(3), InlineData(-1)]
    public async Task A_count_other_than_one_or_two_is_refused_and_calls_no_model(int count)
    {
        var response = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "Families at a pool", count });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Ask for one picture or two.", await Detail(response));
        Assert.Empty(gemini.Calls);
        // A count of two is what leaving it out means.
        var two = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "Families at a pool", count = 2 });
        Assert.Equal(2, (await two.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("options").GetArrayLength());
    }

    [Fact]
    public async Task A_picture_saved_as_the_cover_takes_the_covers_place_and_keeps_the_earlier_images()
    {
        var gallery = await Gallery();
        var first = Id((await Options())[0]);
        (await admin.PostAsJsonAsync(gallery + "/generated", new { imageId = first })).EnsureSuccessStatusCode();
        var second = Id((await Options())[0]);

        var response = await admin.PostAsJsonAsync(gallery + "/generated", new { imageId = second, cover = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<AdminEvent>())!;
        Assert.Equal([first, second], item.Images.Select(image => image.Id));
        Assert.Equal(second, item.CoverId);
        Assert.Equal(Sentence, item.Images[1].Alt);
        Assert.Equal("generated", item.Images[1].Origin);
        // Without `cover`, a later picture joins the gallery and the cover stays.
        var third = Id((await Options())[0]);
        var plain = (await (await admin.PostAsJsonAsync(gallery + "/generated", new { imageId = third })).Content.ReadFromJsonAsync<AdminEvent>())!;
        Assert.Equal(second, plain.CoverId);
    }

    [Fact]
    public async Task A_cover_whose_sentence_does_not_fit_is_described_by_the_events_title()
    {
        gemini.Instead = _ => Gemini.Answer(AdminApiTests.Picture(1184, 864), new string('a', 141));
        var option = (await Options())[0];

        var response = await admin.PostAsJsonAsync(await Gallery() + "/generated", new { imageId = Id(option), cover = true });

        var item = (await response.Content.ReadFromJsonAsync<AdminEvent>())!;
        Assert.Equal("Illustration for Swimming", item.Images[0].Alt);
        Assert.Equal(Id(option), item.CoverId);
    }

    [Fact]
    public async Task A_change_sends_the_picture_and_the_instruction_and_replaces_the_draft()
    {
        var options = await Options();
        var before = await Stored();

        var response = await admin.PostAsJsonAsync($"{Generate}/{Id(options[0])}/change", new { instruction = " warmer light " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(Id(options[0]), Id(changed));
        var parts = gemini.Calls[^1].Body["contents"]![0]!["parts"]!.AsArray();
        Assert.NotNull(parts[0]!["inlineData"]!["data"]);
        Assert.StartsWith("warmer light. Change only that", parts[1]!["text"]!.GetValue<string>());
        Assert.Equal(before, await Stored());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/photos/" + Id(options[0]))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/photos/" + Id(changed))).StatusCode);

        var empty = await admin.PostAsJsonAsync($"{Generate}/{Id(changed)}/change", new { instruction = " " });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task A_hero_comes_from_the_pro_model_and_joins_the_library_as_generated()
    {
        var options = await Options("hero", "A wide beach");

        Assert.All(gemini.Calls, call =>
        {
            Assert.Equal("gemini-3-pro-image-preview", call.Model);
            Assert.Equal("21:9", call.Body["generationConfig"]!["imageConfig"]!["aspectRatio"]!.GetValue<string>());
            Assert.Equal("2K", call.Body["generationConfig"]!["imageConfig"]!["imageSize"]!.GetValue<string>());
            Assert.Contains("A very wide landscape, 21:9.", call.Body["contents"]![0]!["parts"]![0]!["text"]!.GetValue<string>());
        });
        // A hero is not an event's picture.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(await Gallery() + "/generated", new { imageId = Id(options[0]) })).StatusCode);

        var response = await admin.PostAsJsonAsync("/api/admin/collections/heroes/generated", new { imageId = Id(options[0]) });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var hero = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Id(options[0]), hero.GetProperty("photoId").GetString());
        Assert.Equal(Sentence, hero.GetProperty("alt").GetString());
        Assert.True(hero.GetProperty("generated").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/photos/" + Id(options[0]))).StatusCode);

        await using var scope = site.Services.CreateAsyncScope();
        var book = (await scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminDocuments.SingleAsync(doc => doc.Id == "collections")).Data;
        var made = JsonDocument.Parse(book).RootElement.GetProperty("Generated").GetProperty(Id(options[0]));
        Assert.Equal("gemini-3-pro-image-preview", made.GetProperty("Model").GetString());
        Assert.Equal("A wide beach", made.GetProperty("Prompt").GetString());
    }

    [Fact]
    public async Task One_picture_is_enough_and_none_is_a_refusal()
    {
        gemini.Instead = call => call == 1 ? Gemini.Answer(null, "I can’t make that.") : null;
        Assert.Single(await Options());

        gemini.Instead = _ => Gemini.Answer(null, "I can’t make that.");
        var before = await Stored();
        var refused = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "The logo of a team" });
        Assert.Equal((HttpStatusCode)422, refused.StatusCode);
        Assert.Equal("Nano Banana wouldn’t make this one.", await Detail(refused));
        Assert.Equal(before, await Stored());
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task A_failure_never_names_the_key(HttpStatusCode status)
    {
        gemini.Instead = _ => new(status) { Content = new StringContent("API_KEY_INVALID " + Key) };

        var response = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Couldn’t generate an image. Try again.", body);
        Assert.DoesNotContain(Key, body);
    }

    [Theory]
    [InlineData("poster", "A pool", "Choose an event image or a hero.")]
    [InlineData("event", " ", "Describe the image in 1 to 1,000 characters.")]
    public async Task A_request_that_breaks_a_rule_calls_no_model(string kind, string prompt, string message)
    {
        var response = await admin.PostAsJsonAsync(Generate, new { kind, prompt });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, await Detail(response));
        Assert.Empty(gemini.Calls);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = new string('a', 1001) })).StatusCode);
    }

    [Fact]
    public async Task An_admin_generates_three_times_a_minute_and_forty_a_day()
    {
        for (var i = 0; i < 3; i++) await Options();
        var fourth = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" });
        Assert.Equal((HttpStatusCode)429, fourth.StatusCode);
        Assert.Equal("You can generate 3 times a minute. Try again in 60 seconds.", await Detail(fourth));
        Assert.Equal("60", fourth.Headers.GetValues("Retry-After").Single());
        Assert.Equal(6, gemini.Calls.Count);

        for (var i = 3; i < 40; i++)
        {
            site.Clock.Advance(TimeSpan.FromMinutes(1));
            await Options();
        }
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        var last = await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" });
        Assert.Equal((HttpStatusCode)429, last.StatusCode);
        Assert.Equal("You’ve reached today’s limit of 40. Try again tomorrow.", await Detail(last));
    }

    [Fact]
    public async Task Drafts_over_an_hour_old_leave_with_their_pictures()
    {
        var old = await Options();
        site.Clock.Advance(TimeSpan.FromMinutes(61));

        await Options();

        Assert.Equal(2, await Stored());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/photos/" + Id(old[0]))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(await Gallery() + "/generated", new { imageId = Id(old[0]) })).StatusCode);
    }

    [Fact]
    public async Task Only_a_signed_in_admin_with_the_header_generates()
    {
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" })).StatusCode);
        admin.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Generate, new { kind = "event", prompt = "A pool" })).StatusCode);
        Assert.Empty(gemini.Calls);
    }
}
