using Oggio.Application.Collections;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>
/// og collections hero generate: makes a collection's hero with Nano Banana from its name, tagline and description,
/// checks it with the hero rules of an upload and saves it to the collection's draft (L2-357). og collections hero set
/// does the same with a file from the operator's computer (L2-361). Families see either only once the team publishes
/// the collection.
/// </summary>
internal static class CollectionHero
{
    private const int Attempts = 3;
    private const int LongestName = 60;
    private const int LongestTagline = 100;
    private const int LongestDescription = 600;
    private const int LongestTemplate = 1000;
    private const string Actor = "og";
    public const string Change = "generated the hero image with Nano Banana";
    public const string ChangeFromFile = "set the hero image from a file";

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var fromFile = command.Name == "collections hero set";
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
        var slug = given["--collection"].Trim();
        if (slug.Length == 0) return Usage("--collection needs the collection's link.");
        var focus = given.GetValueOrDefault("--keep-in-view", "middle");
        if (focus is not ("top" or "middle" or "bottom")) return Usage("--keep-in-view must be top, middle or bottom.");
        var name = given.GetValueOrDefault("--name")?.Trim();
        if (name is { Length: 0 or > LongestName }) return Usage($"--name needs 1 to {LongestName} characters.");
        var tagline = given.GetValueOrDefault("--tagline")?.Trim();
        if (tagline is { Length: > LongestTagline }) return Usage($"--tagline needs at most {LongestTagline} characters.");
        var description = given.GetValueOrDefault("--description")?.Trim();
        if (description is { Length: > LongestDescription }) return Usage($"--description needs at most {LongestDescription} characters.");
        var template = given.GetValueOrDefault("--prompt-template");
        if (template != null && (template.Length > LongestTemplate || !template.Contains("{name}", StringComparison.Ordinal)))
            return Usage($"--prompt-template needs {{name}} and at most {LongestTemplate:N0} characters.");
        string? file = null, words = null;
        if (fromFile)
        {
            file = Path.GetFullPath(given["--file"]);
            if (!File.Exists(file)) return Usage("--file names no file.");
            words = given["--alt"].Trim();
            if (words.Length is 0 or > 140) return Usage("--alt needs 1 to 140 characters.");
        }

        var report = new TransferReport(command.Name, production ? "production" : "local",
            given.ContainsKey("--json"), output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine(fromFile ? "A production change needs --confirm. Use --dry-run to check the file first."
                : "A production change needs --confirm. Use --dry-run to see the prompt and the cost first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var key = fromFile ? null : environment.Configuration(NanoBanana.KeyName);
        if (!fromFile && !preview && string.IsNullOrWhiteSpace(key))
        {
            error.WriteLine($"Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set {NanoBanana.KeyName}.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }

        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, CollectionHeroStore.Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var outcome = new Outcome(slug, "failed", Focus: focus);
            try
            {
                return Generate(target, slug, focus, name, tagline, description, template, key, file, words, preview, report,
                    value => outcome = value, () => outcome, error, environment);
            }
            catch (GenerationRefusedException refused)
            {
                error.WriteLine(refused.Message);
                return report.Finish("refused", ExitCodes.Refused, outcome.Counts(), "Nothing was changed.");
            }
            catch (CommitUnknownException)
            {
                error.WriteLine("The connection was lost while saving, so the outcome is unknown. Open the collection in");
                error.WriteLine("Oggio Admin to see whether its draft has the new hero before running the command again.");
                return report.Finish("unknown", ExitCodes.Failed, outcome.Counts(), "The outcome is unknown.");
            }
            catch (OperationCanceledException)
            {
                error.WriteLine("Cancelled.");
            }
            catch (Exception failure) when (failure is IOException or ArgumentException or InvalidDataException)
            {
                error.WriteLine(failure.Message);
            }
            catch (System.Data.Common.DbException failure)
            {
                var known = TargetResolver.Failure(failure);
                error.WriteLine(known.Message);
                if (known.Exit == ExitCodes.Refused) return report.Finish("refused", known.Exit, outcome.Counts(), "Nothing was changed.");
            }
            // A stack trace could quote stored or input values.
            catch (Exception)
            {
                error.WriteLine("og could not complete the command.");
            }
            return report.Finish("failed", ExitCodes.Failed, outcome.Counts(), "Nothing was changed.");
        }
    }

    /// <summary>What happened to the collection, for the line on standard error and the summary.</summary>
    private sealed record Outcome(string Collection, string Result, string? Image = null, string? Alt = null,
        string? Focus = null, string? Prompt = null, decimal? EstimatedCostUsd = null)
    {
        public object Counts() => new
        {
            collection = Collection, result = Result, image = Image, alt = Alt, focus = Focus, prompt = Prompt,
            estimatedCostUsd = EstimatedCostUsd
        };
    }

    /// <param name="file">The picture to use instead of generating one, with <paramref name="words"/> as its alt text.</param>
    private static int Generate(Target target, string slug, string focus, string? name, string? tagline, string? description,
        string? template, string? key, string? file, string? words, bool preview, TransferReport report, Action<Outcome> record,
        Func<Outcome> current, TextWriter error, CliEnvironment environment)
    {
        var copy = CollectionHeroStore.Read(target.Connection, target.Production);
        var item = copy?.Book.Collections.FirstOrDefault(c => c.Draft.Slug == slug) ??
                   copy?.Book.Collections.FirstOrDefault(c => c.Live?.Slug == slug);
        if (copy == null || item == null)
        {
            error.WriteLine("No collection has that link. Copy it from Oggio Admin › Collections.");
            return report.Finish("invalid", ExitCodes.Usage, current().Counts(), "Nothing was changed.");
        }
        if (item.GoesLiveAt != null) return Scheduled(report, current, error);
        var draft = item.Draft;
        var prompt = "";
        byte[] bytes;
        string alt;
        if (file != null)
        {
            // An upload in Oggio Admin has the same limit. A larger file is never read.
            bytes = new FileInfo(file).Length > PhotoEncoder.MaximumBytes
                ? throw new ArgumentException("Choose a JPG or PNG up to 8 MB.") : File.ReadAllBytes(file);
            alt = words!;
        }
        else
        {
            prompt = NanoBanana.HeroPrompt(name ?? draft.Name, tagline ?? draft.Tagline, description ?? draft.Intro, template);
            record(current() with { Prompt = prompt });
            report.Progress($"prompt: {prompt}");

            if (preview)
            {
                record(current() with { Result = "would generate", EstimatedCostUsd = NanoBanana.HeroPricePerImage });
                Line(report, current());
                return report.Finish("completed", ExitCodes.Success, current().Counts(), FormattableString.Invariant(
                    $"1 hero to generate. Generating it would cost about ${NanoBanana.HeroPricePerImage:0.00} at ${NanoBanana.HeroPricePerImage} each.") +
                    " Preview only. Nothing was changed.");
            }

            using var http = environment.Http();
            var generated = NanoBanana.ForHero(http, key!).Generate(prompt, environment.Cancel).GetAwaiter().GetResult();
            bytes = generated.Bytes;
            alt = generated.Alt ?? Fit($"Illustration for {draft.Name}");
        }
        var photo = HeroCrop.Encode(bytes);
        if (preview)
        {
            // A file is read, checked and encoded in a preview, as og events images set does.
            record(current() with { Result = "would set", Alt = alt });
            Line(report, current());
            return report.Finish("completed", ExitCodes.Success, current().Counts(), "1 hero to set. Preview only. Nothing was changed.");
        }
        var id = Guid.NewGuid();
        var photoId = id.ToString("N");
        var hero = new HeroImage(photoId, alt, focus);
        environment.Fault?.Invoke("hero.prepared");

        var now = environment.Clock.GetUtcNow();
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (attempt > 0) copy = CollectionHeroStore.Read(target.Connection, target.Production);
            var book = copy!.Book;
            var index = book.Collections.FindIndex(c => c.Id == item.Id);
            if (index < 0)
            {
                error.WriteLine("The collection is no longer in Oggio Admin. Nothing was changed.");
                return report.Finish("failed", ExitCodes.Failed, current().Counts(), "Nothing was changed.");
            }
            var stored = book.Collections[index];
            if (stored.GoesLiveAt != null) return Scheduled(report, current, error);
            book.Collections[index] = stored with
            {
                Draft = stored.Draft with { Hero = hero }, Version = stored.Version + 1,
                History = [.. stored.History, new(file == null ? Change : ChangeFromFile, Actor, now)]
            };
            book.Uploads[photoId] = now;
            if (file == null) book.Generated[photoId] = new(NanoBanana.HeroModel, prompt, now);
            if (CollectionHeroStore.Save(target.Connection, target.Production, book, copy.Version, new(id, photo), environment.Cancel))
            {
                record(current() with { Result = "added", Image = photoId, Alt = alt });
                Line(report, current());
                report.Progress("Check the hero and its alt text in Oggio Admin › Collections, then publish the collection.");
                return report.Finish("completed", ExitCodes.Success, current().Counts(),
                    "1 hero added to the draft. Saved.");
            }
        }
        error.WriteLine("The collections kept changing while og saved. Nothing was changed. Run the command again.");
        return report.Finish("failed", ExitCodes.Failed, current().Counts(), "Nothing was changed.");
    }

    // A scheduled draft goes live on its own, so a hero nobody reviewed would reach families.
    private static int Scheduled(TransferReport report, Func<Outcome> current, TextWriter error)
    {
        error.WriteLine("This collection is scheduled to go live. Unschedule it in Oggio Admin first, so that the new hero is reviewed before families see it.");
        return report.Finish("refused", ExitCodes.Refused, current().Counts(), "Nothing was changed.");
    }

    private static string Fit(string text) => text.Length <= 140 ? text : text[..139].TrimEnd() + "…";

    private static void Line(TransferReport report, Outcome outcome)
    {
        var detail = string.Join("  ", new[] { outcome.Image, $"keep in view: {outcome.Focus}",
            outcome.Alt == null ? null : $"alt: {outcome.Alt}" }.Where(x => x != null));
        report.Progress($"collection {outcome.Collection}  {outcome.Result}  {detail}");
    }
}
