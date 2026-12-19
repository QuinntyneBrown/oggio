using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Images;

namespace Oggio.Api;

/// <summary>One picture the model made, for the admin to pick (L2-366 criterion 4).</summary>
public sealed record GeneratedOption(string Id, string Src, string Alt);
public sealed record GeneratedOptions(GeneratedOption[] Options);

/// <summary>A generated picture that no event or collection uses yet. Its photo is stored under the same ID.</summary>
public sealed record ImageDraft(string Id, string By, string Kind, string Prompt, string Model, string Alt, string Hash,
    string Size, string Dims, DateTimeOffset At);

/// <summary>The "image-drafts" admin document: the drafts, and when each admin asked the model for a picture.</summary>
public sealed class ImageDraftBook
{
    public List<ImageDraft> Drafts { get; init; } = [];
    public Dictionary<string, List<DateTimeOffset>> Calls { get; init; } = [];
}

/// <summary>A generation that cannot go on, with the status and the words for the admin.</summary>
public sealed class GenerationProblemException(int status, string detail, TimeSpan? wait = null) : Exception(detail)
{
    public int Status => status;
    public TimeSpan? Wait => wait;
}

/// <summary>
/// Pictures made with Nano Banana in Oggio Admin (L2-363 to L2-366). The model is called only here, with a key
/// that never leaves the server. What it makes is a draft until its maker adds it to an event or a collection.
/// </summary>
public sealed class GeneratedImages(FamilyDb db, AdminDirectory directory, IConfiguration config, TimeProvider clock,
    [FromKeyedServices("images")] HttpClient http, ILogger<GeneratedImages> log)
{
    public const string DocumentId = "image-drafts";
    public const string KeyName = "Images:Gemini:ApiKey";
    public const int PerMinute = 3;
    public const int PerDay = 40;
    private const string Expired = "These options have expired. Generate again.";
    private const string Failed = "Couldn’t generate an image. Try again.";
    private static readonly TimeSpan KeptFor = TimeSpan.FromHours(1);
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(90);

    public static bool Available(IConfiguration config) => !string.IsNullOrWhiteSpace(config[KeyName]);

    private NanoBanana Model(string kind) => kind == "hero" ? NanoBanana.ForHero(http, config[KeyName]!)
        : new(http, config[KeyName]!, NanoBanana.Model, "4:3");

    /// <summary>
    /// Two pictures for one prompt, or one where the page shows only one (L2-410). One is enough to answer.
    /// Either way the request counts once towards the limits.
    /// </summary>
    internal async Task<GeneratedOptions> Generate(string? kind, string? typed, int count, CancellationToken token)
    {
        if (!Available(config)) throw new GenerationProblemException(503, "Image generation isn’t set up.");
        if (kind is not ("event" or "hero")) throw new ArgumentException("Choose an event image or a hero.");
        var prompt = typed?.Trim() ?? "";
        if (prompt.Length is < 1 or > 1000) throw new ArgumentException("Describe the image in 1 to 1,000 characters.");
        if (count is not (1 or 2)) throw new ArgumentException("Ask for one picture or two.");
        await Enter(token);
        var model = Model(kind);
        var full = prompt + " " + (kind == "hero" ? NanoBanana.HeroRules : NanoBanana.AdminRules);
        Func<string, CancellationToken, Task<GeneratedImage>> one = model.Generate;
        var made = await Ask([.. Enumerable.Repeat(one, count)], full, kind, token);
        var drafts = await Keep(kind, prompt, made, null, token);
        return new([.. drafts.Select(Option)]);
    }

    /// <summary>The picked option made again from its picture and an instruction. It replaces the draft.</summary>
    internal async Task<GeneratedOption> Change(Guid id, string? typed, CancellationToken token)
    {
        if (!Available(config)) throw new GenerationProblemException(503, "Image generation isn’t set up.");
        var instruction = typed?.Trim() ?? "";
        if (instruction.Length is < 1 or > 200) throw new ArgumentException("Say what to change in 1 to 200 characters.");
        var draft = await Mine(id, null, token);
        var photo = await db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new GenerationProblemException(409, Expired);
        await Enter(token);
        var model = Model(draft.Kind);
        var made = await Ask([(prompt, limit) => model.Change(photo.Bytes, photo.ContentType, prompt, limit)],
            instruction + ". " + NanoBanana.ChangeRules, draft.Kind, token);
        return Option((await Keep(draft.Kind, draft.Prompt, made, draft.Id, token))[0]);
    }

    /// <summary>A draft's photo, for the admin who made it and nobody else.</summary>
    internal async Task<AdminPhoto?> Photo(Guid id, CancellationToken token)
    {
        var key = id.ToString("N");
        var mine = Book(await Load(token)).Drafts.Any(draft => draft.Id == key && draft.By == directory.Me.Id);
        return mine ? await db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(photo => photo.Id == id, token) : null;
    }

    /// <summary>
    /// Takes a draft of one kind out of the book for its maker, without saving. The caller's own save stores the
    /// event or the collection that now uses the photo in the same write.
    /// </summary>
    internal async Task<ImageDraft> Take(string? imageId, string kind, CancellationToken token)
    {
        if (!Guid.TryParseExact(imageId, "N", out var id)) throw new GenerationProblemException(409, Expired);
        var row = await Load(token);
        var book = Book(row);
        var draft = Find(book, id, kind);
        book.Drafts.Remove(draft);
        Write(row!, book);
        return draft;
    }

    /// <summary>The image an event's gallery gains from a draft (L2-364 criterion 6).</summary>
    internal EventImage Image(ImageDraft draft) =>
        new(draft.Id, "/api/admin/photos/" + draft.Id, draft.Alt, draft.Size, draft.Dims, directory.Me.Name,
            PhotoUpload.Day(clock.GetUtcNow()))
        {
            Origin = "generated", Model = draft.Model, Prompt = draft.Prompt, Hash = draft.Hash
        };

    internal GeneratedHero Hero(ImageDraft draft) => new(draft.Model, draft.Prompt, clock.GetUtcNow());

    private static GeneratedOption Option(ImageDraft draft) => new(draft.Id, "/api/admin/photos/" + draft.Id, draft.Alt);

    private async Task<ImageDraft> Mine(Guid id, string? kind, CancellationToken token) => Find(Book(await Load(token)), id, kind);

    private ImageDraft Find(ImageDraftBook book, Guid id, string? kind)
    {
        var key = id.ToString("N");
        return book.Drafts.FirstOrDefault(draft => draft.Id == key && draft.By == directory.Me.Id &&
            (kind == null || draft.Kind == kind) && clock.GetUtcNow() - draft.At <= KeptFor)
            ?? throw new GenerationProblemException(409, Expired);
    }

    private Task<AdminDocument?> Load(CancellationToken token) =>
        db.AdminDocuments.SingleOrDefaultAsync(doc => doc.Id == DocumentId, token);

    private static ImageDraftBook Book(AdminDocument? row) =>
        row == null ? new() : JsonSerializer.Deserialize<ImageDraftBook>(row.Data)!;

    private static void Write(AdminDocument row, ImageDraftBook book)
    {
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
    }

    // The book is read again when another replica wrote first, so both changes are kept.
    private async Task<T> Save<T>(Func<ImageDraftBook, T> change, CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            var row = await Load(token);
            var book = Book(row);
            var result = change(book);
            if (row == null) db.AdminDocuments.Add(row = new() { Id = DocumentId, Data = "" });
            Write(row, book);
            try
            {
                await db.SaveChangesAsync(token);
                return result;
            }
            catch (DbUpdateException) when (attempt < 2) { db.ChangeTracker.Clear(); }
        }
    }

    // Counts this request, or refuses it before any model is called (L2-366 criterion 7).
    private async Task Enter(CancellationToken token)
    {
        var problem = await Save(book =>
        {
            var now = clock.GetUtcNow();
            foreach (var (admin, calls) in book.Calls.ToArray())
            {
                calls.RemoveAll(at => now - at >= TimeSpan.FromDays(1));
                if (calls.Count == 0) book.Calls.Remove(admin);
            }
            foreach (var old in book.Drafts.Where(draft => now - draft.At > KeptFor).ToArray())
            {
                book.Drafts.Remove(old);
                db.AdminPhotos.Remove(new() { Id = Guid.Parse(old.Id), Bytes = [], ContentType = "" });
            }
            if (!book.Calls.TryGetValue(directory.Me.Id, out var mine)) book.Calls[directory.Me.Id] = mine = [];
            var recent = mine.Where(at => now - at < TimeSpan.FromMinutes(1)).ToArray();
            if (recent.Length >= PerMinute)
            {
                var wait = recent[0] + TimeSpan.FromMinutes(1) - now;
                var seconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
                return new GenerationProblemException(429,
                    $"You can generate {PerMinute} times a minute. Try again in {seconds} {(seconds == 1 ? "second" : "seconds")}.", wait);
            }
            if (mine.Count >= PerDay)
                return new GenerationProblemException(429, $"You’ve reached today’s limit of {PerDay}. Try again tomorrow.",
                    mine[0] + TimeSpan.FromDays(1) - now);
            mine.Add(now);
            return null;
        }, token);
        if (problem != null) throw problem;
    }

    // Every request at once, within the deadline. A picture that breaks a rule is not offered.
    private async Task<(GeneratedImage Made, EncodedPhoto Photo)[]> Ask(Func<string, CancellationToken, Task<GeneratedImage>>[] requests,
        string prompt, string kind, CancellationToken token)
    {
        using var deadline = new CancellationTokenSource(Deadline, clock);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
        var declined = false;
        async Task<(GeneratedImage, EncodedPhoto)?> One(Func<string, CancellationToken, Task<GeneratedImage>> request)
        {
            try
            {
                var made = await request(prompt, limit.Token);
                await PhotoEncoder.Decoder.WaitAsync(limit.Token);
                try
                {
                    return (made, kind == "hero" ? HeroCrop.Encode(made.Bytes) : PhotoEncoder.Encode(made.Bytes, PhotoEncoder.WebWidth));
                }
                finally { PhotoEncoder.Decoder.Release(); }
            }
            catch (GenerationDeclinedException) { declined = true; }
            // None of these messages holds the key: it travels only in a header (L2-366 criterion 2).
            catch (Exception reason) when (reason is IOException or GenerationRefusedException or ArgumentException)
            {
                log.LogWarning("Image generation failed: {Reason}", reason.Message);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                log.LogWarning("Image generation took over {Seconds} seconds.", Deadline.TotalSeconds);
            }
            return null;
        }
        var made = (await Task.WhenAll(requests.Select(One))).OfType<(GeneratedImage, EncodedPhoto)>().ToArray();
        if (made.Length > 0) return made;
        throw declined ? new GenerationProblemException(422, "Nano Banana wouldn’t make this one.")
            : new GenerationProblemException(503, Failed);
    }

    private async Task<ImageDraft[]> Keep(string kind, string prompt, (GeneratedImage Made, EncodedPhoto Photo)[] made, string? replaces,
        CancellationToken token)
    {
        var model = kind == "hero" ? NanoBanana.HeroModel : NanoBanana.Model;
        var now = clock.GetUtcNow();
        var drafts = made.Select(one => (one.Photo, Id: Guid.NewGuid())).Select((one, at) => (one.Photo, one.Id,
            Draft: new ImageDraft(one.Id.ToString("N"), directory.Me.Id, kind, prompt, model, made[at].Made.Alt ?? "", one.Photo.Hash,
                one.Photo.Size, one.Photo.Dims, now))).ToArray();
        return await Save(book =>
        {
            if (replaces != null && book.Drafts.RemoveAll(draft => draft.Id == replaces) > 0)
                db.AdminPhotos.Remove(new() { Id = Guid.Parse(replaces), Bytes = [], ContentType = "" });
            foreach (var (photo, id, draft) in drafts)
            {
                db.AdminPhotos.Add(new() { Id = id, Bytes = photo.Bytes, ContentType = photo.ContentType });
                book.Drafts.Add(draft);
            }
            return drafts.Select(one => one.Draft).ToArray();
        }, token);
    }
}
