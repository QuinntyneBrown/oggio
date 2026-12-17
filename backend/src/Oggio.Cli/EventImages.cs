using System.Globalization;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>
/// og events images: adds pictures to one event or a batch, from a file, the event's own listing or Nano Banana,
/// and removes them (L2-345 to L2-351). Pictures land in Oggio Admin's Event Images with the same rules.
/// </summary>
internal static class EventImages
{
    public const int MaximumLimit = 500;
    internal const int FetchDefault = 50;
    private const int Attempts = 3;
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    /// <summary>A picture ready to add, before the catalogue has been merged.</summary>
    private sealed record Addition(string Event, NewPhoto Photo, EventImage Image, bool Cover);

    /// <summary>What happened to one event, for the lines on standard error and the summary.</summary>
    internal sealed record Outcome(string Event, string Result, string? Image = null, bool Cover = false, string? Reason = null,
        string? Alt = null);

    public static bool ValidTemplate(string template) =>
        template.Length <= 1000 && template.Contains("{title}", StringComparison.Ordinal);

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var verb = command.Name["events images ".Length..];
        int Usage(string message)
        {
            error.WriteLine(message);
            error.WriteLine("Run og --help for commands and examples.");
            return ExitCodes.Usage;
        }

        // Every flag is settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage("Choose exactly one of --local or --production.");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return Usage("Use --dry-run or --confirm, not both.");
        var cover = given.ContainsKey("--cover");
        var missing = given.ContainsKey("--missing-only");
        var single = given.GetValueOrDefault("--event")?.Trim();
        int? limit = null;
        if (given.TryGetValue("--limit", out var limitText))
        {
            if (!int.TryParse(limitText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed is < 1 or > MaximumLimit)
                return Usage($"--limit must be a whole number from 1 to {MaximumLimit}.");
            limit = parsed;
        }
        if (verb is "fetch" or "generate")
        {
            if (missing == (single != null)) return Usage("Choose exactly one of --event or --missing-only.");
            if (limit != null && !missing) return Usage("Use --limit with --missing-only.");
            if (verb == "generate" && missing && limit == null)
                return Usage("Generating for more than one event needs --limit, so that a run cannot cost more than you expect.");
        }
        if (single is { Length: 0 }) return Usage("--event needs an event ID.");
        var template = given.GetValueOrDefault("--prompt-template");
        if (template != null && !ValidTemplate(template))
            return Usage("--prompt-template needs {title} and at most 1,000 characters.");
        var alt = given.GetValueOrDefault("--alt")?.Trim();
        if (alt is { Length: 0 or > 140 }) return Usage("--alt needs 1 to 140 characters.");

        ImageRequest[] requests = [];
        if (verb == "set")
        {
            var file = Path.GetFullPath(given["--file"]);
            if (!File.Exists(file)) return Usage("--file names no file.");
            requests = [new(single!, "file", file, alt, cover, null)];
        }
        else if (verb == "apply")
        {
            if (!File.Exists(given["--input"])) return Usage("--input names no file.");
            var (read, problems) = ImageManifest.Read(given["--input"]);
            if (problems.Count > 0)
            {
                foreach (var (path, code) in problems.Take(100)) error.WriteLine($"{path}  {code}");
                if (problems.Count > 100) error.WriteLine($"{problems.Count - 100} more problems are not listed.");
                error.WriteLine("The manifest is invalid. Nothing was changed.");
                return ExitCodes.Usage;
            }
            requests = read;
        }

        var report = new TransferReport("images " + verb, production ? "production" : "local", given.ContainsKey("--json"),
            output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var generating = verb == "generate" || requests.Any(r => r.Source == "generated");
        var key = environment.Configuration(NanoBanana.KeyName);
        if (generating && !preview && string.IsNullOrWhiteSpace(key))
        {
            error.WriteLine($"Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set {NanoBanana.KeyName}.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }

        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, ImageStore.Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var outcomes = new List<Outcome>();
            object Summary() => Counts(outcomes, generating);
            return Guarded(report, Summary, error, () => Apply(verb, target, given, requests, single, missing, limit, cover,
                template, key, preview, outcomes, report, Summary, error, environment));
        }
    }

    /// <summary>The counts of a run and each event's result, for the summary.</summary>
    internal static object Counts(List<Outcome> outcomes, bool generating) => new
    {
        selected = outcomes.Count,
        added = outcomes.Count(o => o.Result == "added"),
        removed = outcomes.Count(o => o.Result == "removed"),
        unchanged = outcomes.Count(o => o.Result == "unchanged"),
        planned = outcomes.Count(o => o.Result.StartsWith("would", StringComparison.Ordinal)),
        skipped = outcomes.Count(o => o.Result == "skipped"),
        failed = outcomes.Count(o => o.Result == "failed"),
        estimatedCostUsd = generating ? outcomes.Count(o => o.Result == "would generate") * NanoBanana.PricePerImage : (decimal?)null,
        events = outcomes.Select(o => new { @event = o.Event, result = o.Result, image = o.Image, cover = o.Cover, alt = o.Alt, reason = o.Reason })
    };

    /// <summary>Runs the work on an open database and turns each failure into its message and exit code.</summary>
    internal static int Guarded(TransferReport report, Func<object> counts, TextWriter error, Func<int> work)
    {
        try
        {
            return work();
        }
        catch (GenerationRefusedException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish("refused", ExitCodes.Refused, counts(), "Nothing was changed.");
        }
        catch (CommitUnknownException)
        {
            error.WriteLine("The connection was lost while saving, so the outcome is unknown. Run the same command with --dry-run:");
            error.WriteLine("pictures that were saved show as unchanged.");
            return report.Finish("unknown", ExitCodes.Failed, counts(), "The outcome is unknown.");
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Cancelled.");
        }
        catch (InvalidDataException failure)
        {
            error.WriteLine(failure.Message);
        }
        catch (System.Data.Common.DbException failure)
        {
            var known = TargetResolver.Failure(failure);
            error.WriteLine(known.Message);
            if (known.Exit == ExitCodes.Refused) return report.Finish("refused", known.Exit, counts(), "Nothing was changed.");
        }
        // A stack trace could quote stored or input values.
        catch (Exception)
        {
            error.WriteLine("og could not complete the command.");
        }
        return report.Finish("failed", ExitCodes.Failed, counts(), "Nothing was changed.");
    }

    /// <param name="closing">Lines another command adds to standard error once every event has its result (L2-361).</param>
    internal static int Apply(string verb, Target target, Dictionary<string, string> given, ImageRequest[] requests,
        string? single, bool missing, int? limit, bool cover, string? template, string? key, bool preview,
        List<Outcome> outcomes, TransferReport report, Func<object> counts, TextWriter error, CliEnvironment environment,
        Action? closing = null)
    {
        var now = environment.Clock.GetUtcNow();
        var events = ImageStore.Events(target.Connection, target.Production, now);
        var copy = ImageStore.Read(target.Connection, null, target.Production);

        AdminEvent? Current(Catalogue state, string id) =>
            state.Edits.GetValueOrDefault(id) is { } edited
                ? events.TryGetValue(id, out var live) ? AdminEvent.From(live) with { CoverId = edited.CoverId, Images = edited.Images } : edited
                : events.TryGetValue(id, out var listing) ? AdminEvent.From(listing)
                : id == AdminEvent.Original.Id ? AdminEvent.Original : null;

        if (verb == "remove")
            return Remove(target, copy, single!, given["--image"], Current, preview, outcomes, report, counts, error, environment);

        if (verb is "fetch" or "generate")
            requests = missing
                ? [.. events.OrderBy(pair => pair.Value.Start).ThenBy(pair => pair.Key, StringComparer.Ordinal)
                    .Where(pair => Current(copy.State, pair.Key)?.Cover == null)
                    .Take(limit ?? (verb == "fetch" ? FetchDefault : 0))
                    .Select(pair => new ImageRequest(pair.Key, verb == "fetch" ? "listing" : "generated", null, null, cover, template))]
                : [new(single!, verb == "fetch" ? "listing" : "generated", null, null, cover, template)];
        if (requests.Length == 0)
        {
            report.Progress("Every upcoming event already has a cover.");
            return report.Finish("completed", ExitCodes.Success, counts(), "Nothing needed a picture. Nothing was changed.");
        }
        if (single != null && Current(copy.State, single) == null)
        {
            error.WriteLine("No event has that ID. Copy it from Oggio Admin or an export.");
            return report.Finish("invalid", ExitCodes.Usage, counts(), "Nothing was changed.");
        }

        using var http = environment.Http();
        var finder = new ListingImages(http, environment.Pause);
        var model = string.IsNullOrWhiteSpace(key) ? null : new NanoBanana(http, key);
        var additions = new List<Addition>();
        var refusal = (GenerationRefusedException?)null;
        foreach (var request in requests)
        {
            environment.Cancel.ThrowIfCancellationRequested();
            var item = Current(copy.State, request.Event);
            if (item == null)
            {
                Record(outcomes, report, new(request.Event, "skipped", Reason: "no event has that ID"));
                continue;
            }
            if (refusal != null)
            {
                Record(outcomes, report, new(request.Event, "skipped", Reason: "Gemini refused the key"));
                continue;
            }
            try
            {
                var addition = Prepare(request, item, events.GetValueOrDefault(request.Event), preview, finder, model, now, environment.Cancel);
                if (addition == null)
                    Record(outcomes, report, new(request.Event, "would generate", Cover: request.Cover || item.Cover == null));
                else if (item.Images.Any(image => image.Hash == addition.Image.Hash))
                    Record(outcomes, report, new(request.Event, "unchanged", item.Images.First(image => image.Hash == addition.Image.Hash).Id));
                else
                {
                    var becomesCover = addition.Cover || item.Cover == null;
                    additions.Add(addition with { Cover = becomesCover });
                    if (preview) Record(outcomes, report, new(request.Event, "would add", Cover: becomesCover, Alt: addition.Image.Alt));
                }
            }
            catch (Skip skip) { Record(outcomes, report, new(request.Event, "skipped", Reason: skip.Message)); }
            catch (ArgumentException rule) { Record(outcomes, report, new(request.Event, "failed", Reason: rule.Message)); }
            catch (IOException failure) { Record(outcomes, report, new(request.Event, "failed", Reason: failure.Message)); }
            catch (GenerationRefusedException refused)
            {
                refusal = refused;
                Record(outcomes, report, new(request.Event, "skipped", Reason: "Gemini refused the key"));
            }
        }

        var excluded = outcomes.Any(o => o.Result is "skipped" or "failed");
        if (preview)
        {
            var cost = outcomes.Count(o => o.Result == "would generate");
            var sentence = Sentence(outcomes) + (cost == 0 ? "" :
                FormattableString.Invariant($" Generating {cost} would cost about ${cost * NanoBanana.PricePerImage:0.00} at ${NanoBanana.PricePerImage} each.")) +
                " Preview only. Nothing was changed.";
            closing?.Invoke();
            return report.Finish(excluded ? "completedWithExclusions" : "completed", excluded ? ExitCodes.Excluded : ExitCodes.Success, counts(), sentence);
        }

        if (additions.Count > 0)
        {
            environment.Fault?.Invoke("images.prepared");
            var saved = Save(target, copy, environment, state =>
            {
                var kept = new List<Addition>();
                foreach (var addition in additions)
                {
                    var item = Current(state, addition.Event)!;
                    if (item.Images.Any(image => image.Hash == addition.Image.Hash)) continue;
                    state.Edits[addition.Event] = item with
                    {
                        Images = [.. item.Images, addition.Image],
                        CoverId = addition.Cover ? addition.Image.Id : item.CoverId
                    };
                    kept.Add(addition);
                }
                return kept;
            });
            if (saved == null)
            {
                error.WriteLine("The catalogue kept changing while og saved. Nothing was changed. Run the command again.");
                return report.Finish("failed", ExitCodes.Failed, counts(), "Nothing was changed.");
            }
            foreach (var addition in additions)
                Record(outcomes, report, saved.Contains(addition)
                    ? new(addition.Event, "added", addition.Image.Id, addition.Cover, Alt: addition.Image.Alt)
                    : new(addition.Event, "unchanged"));
            report.Progress("Check the alt text of new pictures in Oggio Admin › Events › Images.");
        }
        closing?.Invoke();
        if (refusal != null)
        {
            error.WriteLine(refusal.Message);
            return report.Finish("refused", ExitCodes.Refused, counts(), Sentence(outcomes) + " Generation stopped.");
        }
        return report.Finish(excluded ? "completedWithExclusions" : "completed", excluded ? ExitCodes.Excluded : ExitCodes.Success,
            counts(), Sentence(outcomes) + (additions.Count > 0 ? " Saved." : " Nothing was changed."));
    }

    private sealed class Skip(string reason) : Exception(reason);

    /// <summary>The picture for one request, encoded and described. Null for a generation a preview only counts.</summary>
    private static Addition? Prepare(ImageRequest request, AdminEvent item, Listing? listing, bool preview,
        ListingImages finder, NanoBanana? model, DateTimeOffset now, CancellationToken cancel)
    {
        EncodedPhoto photo;
        string description, by;
        string? source = null, prompt = null, used = null;
        switch (request.Source)
        {
            case "file":
                var bytes = new FileInfo(request.File!).Length > PhotoEncoder.MaximumBytes
                    ? throw new ArgumentException("Choose a JPG or PNG up to 8 MB.") : File.ReadAllBytes(request.File!);
                photo = PhotoEncoder.Encode(bytes, PhotoEncoder.UploadWidth);
                description = request.Alt!;
                by = "og · from a file";
                break;
            case "listing":
                if (listing == null) throw new Skip("the event has no listing to read");
                var (found, reason) = finder.Find(listing, cancel).GetAwaiter().GetResult();
                if (found == null) throw new Skip(reason!);
                photo = PhotoEncoder.Encode(found.Bytes, PhotoEncoder.WebWidth);
                description = request.Alt ?? Fit(found.Alt) ?? Fit($"{item.Title}, from the organiser’s listing")!;
                source = found.Source.AbsoluteUri;
                by = $"og · from {found.Source.IdnHost}";
                break;
            default:
                prompt = NanoBanana.Prompt(item.Title, item.Venue, listing?.Category, request.Template);
                if (preview) return null;
                var generated = model!.Generate(prompt, cancel).GetAwaiter().GetResult();
                photo = PhotoEncoder.Encode(generated.Bytes, PhotoEncoder.WebWidth);
                description = request.Alt ?? generated.Alt ?? Fit($"Illustration for {item.Title}")!;
                used = NanoBanana.Model;
                by = $"og · AI-generated with {NanoBanana.Model}";
                break;
        }
        var id = Guid.NewGuid();
        var day = TimeZoneInfo.ConvertTime(now, Toronto).ToString("d MMM", CultureInfo.InvariantCulture);
        var image = new EventImage(id.ToString("N"), $"/api/admin/photos/{id:N}", description, photo.Size, photo.Dims, by, day)
        {
            Origin = request.Source, SourceUrl = source, Model = used, Prompt = prompt, Hash = photo.Hash
        };
        return new(request.Event, new(id, photo), image, request.Cover);
    }

    private static string? Fit(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim() is var trimmed && trimmed.Length <= 140 ? trimmed : trimmed[..139].TrimEnd() + "…";

    private static int Remove(Target target, CatalogueCopy copy, string eventId, string imageId,
        Func<Catalogue, string, AdminEvent?> current, bool preview, List<Outcome> outcomes, TransferReport report,
        Func<object> counts, TextWriter error, CliEnvironment environment)
    {
        var item = current(copy.State, eventId);
        if (item == null || item.Images.All(image => image.Id != imageId))
        {
            error.WriteLine("That event has no picture with that ID.");
            return report.Finish("invalid", ExitCodes.Usage, counts(), "Nothing was changed.");
        }
        if (Protected(copy.State, eventId, item, imageId))
        {
            error.WriteLine("This is the cover of the Welcome pick. Choose another home event or add a described picture first.");
            return report.Finish("refused", ExitCodes.Refused, counts(), "Nothing was changed.");
        }
        if (preview)
        {
            Record(outcomes, report, new(eventId, "would remove", imageId, imageId == item.CoverId));
            return report.Finish("completed", ExitCodes.Success, counts(), "1 picture to remove. Preview only. Nothing was changed.");
        }
        var now = environment.Clock.GetUtcNow();
        var saved = Save(target, copy, environment, state =>
        {
            var fresh = current(state, eventId);
            var image = fresh?.Images.FirstOrDefault(i => i.Id == imageId);
            if (fresh == null || image == null || Protected(state, eventId, fresh, imageId)) return [];
            // As in Event Images: the next described picture becomes the cover, and the bytes go once the
            // minute for undo has passed (L2-116).
            var remaining = fresh.Images.Where(other => other.Id != imageId).ToArray();
            var wasCover = imageId == fresh.CoverId;
            state.Deleted.Add(new(eventId, image, Array.IndexOf(fresh.Images, image), wasCover, "og", now.AddMinutes(1)));
            state.Edits[eventId] = fresh with
            {
                Images = remaining,
                CoverId = wasCover ? remaining.FirstOrDefault(other => other.Alt.Length > 0)?.Id : fresh.CoverId
            };
            return [new Addition(eventId, null!, image, wasCover)];
        });
        if (saved is not [_])
        {
            error.WriteLine(saved == null ? "The catalogue kept changing while og saved. Run the command again."
                : "The picture changed while removing it. Nothing was changed.");
            return report.Finish("failed", ExitCodes.Failed, counts(), "Nothing was changed.");
        }
        Record(outcomes, report, new(eventId, "removed", imageId, saved[0].Cover));
        return report.Finish("completed", ExitCodes.Success, counts(), "1 picture removed. Saved.");
    }

    // The Welcome pick must keep a described cover, as in Event Images.
    private static bool Protected(Catalogue state, string eventId, AdminEvent item, string imageId) =>
        eventId == state.DefaultId && imageId == item.CoverId &&
        !item.Images.Any(other => other.Id != imageId && other.Alt.Length > 0);

    /// <summary>
    /// Merges the change into the catalogue as it is now and saves it. Oggio Admin may save in between: then
    /// og reads it again and merges again, up to three times. Null when every attempt met a newer catalogue.
    /// </summary>
    private static List<Addition>? Save(Target target, CatalogueCopy copy, CliEnvironment environment,
        Func<Catalogue, List<Addition>> merge)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (attempt > 0) copy = ImageStore.Read(target.Connection, null, target.Production);
            var kept = merge(copy.State);
            if (kept.Count == 0) return kept;
            var photos = kept.Where(addition => addition.Photo != null).Select(addition => addition.Photo).ToArray();
            if (ImageStore.Save(target.Connection, target.Production, copy.State, copy.Version, photos, environment.Cancel, environment.Fault))
                return kept;
        }
        return null;
    }

    private static void Record(List<Outcome> outcomes, TransferReport report, Outcome outcome)
    {
        outcomes.Add(outcome);
        var detail = string.Join("  ", new[] { outcome.Image, outcome.Cover ? "cover" : null, outcome.Reason,
            outcome.Alt == null ? null : $"alt: {outcome.Alt}" }.Where(x => x != null));
        report.Progress($"event {outcome.Event}  {outcome.Result}{(detail.Length == 0 ? "" : "  " + detail)}");
    }

    private static string Sentence(List<Outcome> outcomes)
    {
        int Count(string result) => outcomes.Count(o => o.Result == result);
        var parts = new (string Label, int Count)[]
        {
            ("added", Count("added")), ("to add", Count("would add")), ("to generate", Count("would generate")),
            ("unchanged", Count("unchanged")), ("skipped", Count("skipped")), ("failed", Count("failed"))
        }.Where(part => part.Count > 0).Select(part => $"{part.Count} {part.Label}");
        var text = string.Join(", ", parts);
        return text.Length == 0 ? "No pictures." : char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }
}
