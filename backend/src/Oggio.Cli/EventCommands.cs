using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>
/// og events create: saves one event as an import of the oggio.ca source, with the checks, comparison and commit of
/// og events import, and gives it a picture from a file or from Nano Banana (L2-370).
/// </summary>
internal static class EventCommands
{
    private const long LargestInput = 1_000_000;
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment) => Create(given, output, error, environment);

    private static int Create(Dictionary<string, string> given, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        int Usage(string message)
        {
            error.WriteLine(message);
            error.WriteLine("Run og --help for commands and examples.");
            return ExitCodes.Usage;
        }

        // Every flag and the whole file are settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage("Choose exactly one of --local or --production.");
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return Usage("Use --dry-run or --confirm, not both.");
        var imageFile = given.GetValueOrDefault("--image-file");
        var generate = given.ContainsKey("--generate-image");
        var alt = given.GetValueOrDefault("--alt")?.Trim();
        var template = given.GetValueOrDefault("--prompt-template");
        if (imageFile != null && generate) return Usage("Choose --image-file or --generate-image, not both.");
        if (imageFile != null && alt == null) return Usage("--image-file needs --alt.");
        if (alt != null && imageFile == null) return Usage("--alt goes with --image-file.");
        if (alt is { Length: 0 or > 140 }) return Usage("--alt needs 1 to 140 characters.");
        if (template != null && !generate) return Usage("--prompt-template goes with --generate-image.");
        if (template != null && !EventImages.ValidTemplate(template))
            return Usage("--prompt-template needs {title} and at most 1,000 characters.");
        if (imageFile != null)
        {
            imageFile = Path.GetFullPath(imageFile);
            if (!File.Exists(imageFile)) return Usage("--image-file names no file.");
        }
        var path = given["--input"];
        if (!File.Exists(path)) return Usage("--input names no file.");
        if (new FileInfo(path).Length > LargestInput) return Usage("--input holds more than one listing's worth of data.");
        JsonObject listing;
        try
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject parsed)
                return Usage("--input must hold one listing as a JSON object.");
            listing = parsed;
        }
        catch (Exception failure) when (failure is JsonException or ArgumentException)
        {
            return Usage("--input is not valid JSON.");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return Usage("--input could not be read.");
        }
        if (listing.ContainsKey("feeds") || listing.ContainsKey("schemaVersion"))
            return Usage("--input must hold the listing itself, not an event file. Use og events import for an event file.");

        var now = environment.Clock.GetUtcNow();
        // A collection offers only verified events, and the operator who creates an event has checked it.
        if (listing["VerifiedAt"] == null) listing["VerifiedAt"] = now.ToString("O");
        var document = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["feeds"] = new JsonArray(new JsonObject
            {
                ["Source"] = Verification.AdminSource, ["Format"] = "admin", ["CheckedAt"] = now.ToString("O"),
                ["Listings"] = new JsonArray(listing.DeepClone())
            })
        };
        using var staged = new StagedFile();
        ValidationResult valid;
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString())))
            valid = TransferReaderV1.Read(stream, now, staged, environment.Cancel);
        var report = new TransferReport("events create", production ? "production" : "local", given.ContainsKey("--json"),
            output, error, environment);
        if (!valid.IsValid)
        {
            foreach (var issue in valid.Issues)
                error.WriteLine($"{issue.Path.Replace("$.feeds[0].Listings[0]", "$", StringComparison.Ordinal)}  {issue.Code}");
            if (valid.ErrorCount > valid.Issues.Count) error.WriteLine($"{valid.ErrorCount - valid.Issues.Count} more problems are not listed.");
            return report.Finish("invalid", ExitCodes.Usage, new { }, "The listing is invalid. Nothing was changed.");
        }
        staged.Seal();
        var item = JsonSerializer.Deserialize<Listing>(listing.ToJsonString())!;
        var id = Verification.EventId(item);

        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var key = environment.Configuration(NanoBanana.KeyName);
        if (generate && !preview && string.IsNullOrWhiteSpace(key))
        {
            error.WriteLine($"Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set {NanoBanana.KeyName}.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }

        var imaging = imageFile != null || generate;
        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, imaging ? ImageStore.Probe(production) : null);
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var result = "";
            string? imageResult = null, prompt = null;
            decimal? cost = null;
            object Counts() => new
            {
                @event = id, title = item.Title, start = item.Start, source = Verification.AdminSource, result,
                image = imageResult, estimatedCostUsd = cost, prompt
            };
            return CollectionCommands.Guarded(report, Counts, error, "an event that was saved shows as unchanged.", () =>
            {
                var plan = ImportPlanner.Compare(staged, target.Connection, target.Production, environment.Cancel);
                foreach (var note in plan.Notes)
                    error.WriteLine($"{note.Path.Replace("$.feeds[0].Listings[0]", "$", StringComparison.Ordinal)}  {note.Reason}");
                if (!plan.CanApply)
                {
                    error.WriteLine("The listing conflicts with a stored copy. Nothing was changed.");
                    return report.Finish("conflict", ExitCodes.Usage, Counts(), "Nothing was changed.");
                }
                if (plan.Counts.Rejected > 0)
                {
                    error.WriteLine("The oggio.ca source is not approved in this database. Start the current Oggio, or deploy it, first.");
                    return report.Finish("invalid", ExitCodes.Usage, Counts(), "Nothing was changed.");
                }
                var change = plan.Counts.Added + plan.Counts.Updated > 0;
                if (change) Warn(item, id, target, now, error);
                result = plan.Counts.Added > 0 ? "create" : plan.Counts.Updated > 0 ? "update" : "unchanged";
                if (preview)
                {
                    if (result != "unchanged") result = "would " + result;
                    if (imageFile != null) imageResult = "would add";
                    if (generate)
                    {
                        imageResult = "would generate";
                        cost = NanoBanana.PricePerImage;
                        prompt = NanoBanana.Prompt(item.Title, item.Venue, item.Category, template);
                    }
                    return report.Finish("completed", ExitCodes.Success, Counts(),
                        $"Event {id}: {result}{(imaging ? ", picture " + imageResult : "")}. Preview only. Nothing was changed.");
                }

                // Every role is checked before the first write, so that a missing one changes nothing.
                if (change && !CollectionEditStore.May(target.Connection, target.Production, "dbo.ApplyEventImport") ||
                    imaging && !CollectionEditStore.May(target.Connection, target.Production, "dbo.SaveEventImages"))
                {
                    error.WriteLine("Creating an event needs the role oggio_transfer_writer, and a picture needs oggio_image_writer as well.");
                    return report.Finish("refused", ExitCodes.Refused, Counts(), "Nothing was changed.");
                }
                if (change)
                {
                    try
                    {
                        environment.Fault?.Invoke("create.compared");
                        TransferCommitter.Apply(staged, plan, target.Connection, target.Production, environment.Cancel, environment.Fault);
                    }
                    catch (ConcurrentChangeException)
                    {
                        error.WriteLine("The oggio.ca source changed while saving. Nothing was changed. Run the command again.");
                        return report.Finish("failed", ExitCodes.Failed, Counts(), "Nothing was changed.");
                    }
                    result = result == "create" ? "created" : "updated";
                }
                if (!imaging)
                    return report.Finish("completed", ExitCodes.Success, Counts(), result == "unchanged"
                        ? $"Event {id} already exists unchanged." : $"Event {id} {result}.");

                var outcomes = new List<EventImages.Outcome>();
                var quiet = new TransferReport("images apply", target.Name, false, TextWriter.Null, error, environment);
                ImageRequest[] requests = [new(id, generate ? "generated" : "file", imageFile, alt, true, template)];
                var code = ExitCodes.Failed;
                try
                {
                    code = EventImages.Apply("apply", target, given, requests, null, false, null, true, template, key, false, outcomes, quiet,
                        () => EventImages.Counts(outcomes, generate), error, environment);
                }
                catch (Exception failure) when (failure is not OperationCanceledException)
                {
                    error.WriteLine("The picture could not be saved.");
                }
                imageResult = outcomes.LastOrDefault()?.Result ?? "failed";
                if (code == ExitCodes.Success && imageResult is "added" or "unchanged")
                    return report.Finish("completed", ExitCodes.Success, Counts(),
                        $"Event {id} {result}, picture {imageResult}.");
                if (imageResult is not ("failed" or "skipped")) imageResult = "failed";
                var why = outcomes.LastOrDefault()?.Reason;
                error.WriteLine($"Event {id} was saved, but its picture was not{(why == null ? "" : ": " + why)}. Add one with:");
                error.WriteLine(generate
                    ? $"  og events images generate --{target.Name} --event {id}{(production ? " --confirm" : "")}"
                    : $"  og events images set --{target.Name} --event {id} --file <picture> --alt \"<describe it>\"{(production ? " --confirm" : "")}");
                return report.Finish("completedWithExclusions", ExitCodes.Excluded, Counts(), $"Event {id} {result}. Its picture was not added.");
            });
        }
    }

    // The same title on the same day at another venue is often a duplicate. It is a warning, never a stop.
    private static void Warn(Listing item, string id, Target target, DateTimeOffset now, TextWriter error)
    {
        var (title, start, venue) = Verification.Key(item);
        var day = TimeZoneInfo.ConvertTime(start, Toronto).Date;
        foreach (var (otherId, other) in ImageStore.Events(target.Connection, target.Production, now))
        {
            var (otherTitle, otherStart, otherVenue) = Verification.Key(other);
            if (otherId != id && otherTitle == title && otherVenue != venue && TimeZoneInfo.ConvertTime(otherStart, Toronto).Date == day)
                error.WriteLine($"event {otherId}  has the same title that day at another venue ({other.Venue}). Creating this one as well.");
        }
    }
}
