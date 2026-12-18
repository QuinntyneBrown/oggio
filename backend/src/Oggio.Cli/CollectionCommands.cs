using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>
/// og collections: lists, shows, exports and updates collections, and fills in the pictures of their events
/// (L2-358, L2-359, L2-361). Every change is a draft unless the command names one collection to publish or schedule.
/// </summary>
internal static class CollectionCommands
{
    private const int Attempts = 3;
    private const string Actor = "og";
    private const string NoSuchLink = "No collection has that link. Copy it from Oggio Admin › Collections.";
    // og never reads which words an email has used, so none count as used here.
    private static readonly HashSet<long> NoneUsed = [];

    /// <summary>The events of the selected database as a collection chooses from them, read with Oggio Admin's own code.</summary>
    private sealed class EventReader : IDisposable
    {
        private readonly EventDetailsCache details;
        private readonly EventPages pages;
        private readonly CollectionEvents events;

        public EventReader(TimeProvider clock)
        {
            var catalog = LocalData.Load();
            details = new(clock);
            pages = new(catalog, details, clock);
            events = new(pages, catalog, clock);
        }

        public CollectionEvents.Open Read(Target target, Catalogue catalogue, CliEnvironment environment) =>
            events.Read(CollectionFacts.Read(target.Connection, target.Production, catalogue, environment.Clock.GetUtcNow()),
                environment.Cancel).GetAwaiter().GetResult();

        public void Dispose()
        {
            pages.Dispose();
            details.Dispose();
        }
    }

    /// <summary>How one collection stands: what families could see of it now, and what it leaves out for lack of a picture.</summary>
    private sealed record Standing(StoredCollection Item, string Slug, string Status, bool ChangesWaiting, int Shown,
        (string Id, DateTimeOffset Start)[] Missing)
    {
        public bool HasHero => Item.Draft.Hero is { PhotoId.Length: > 0, Alt.Length: > 0 };
    }

    private sealed record Change(string Collection, string Result, string? Detail = null, DateTimeOffset? GoesLiveAt = null);

    private static string Probe(bool production) => CollectionHeroStore.Probe(production) + "; " + CollectionFacts.Probe(production);

    private static string Link(StoredCollection item) => item.Live?.Slug ?? item.Draft.Slug;

    private static StoredCollection? Find(CollectionBook book, string slug) =>
        book.Collections.FirstOrDefault(item => item.Draft.Slug == slug) ?? book.Collections.FirstOrDefault(item => item.Live?.Slug == slug);

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var verb = command.Name["collections ".Length..];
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
        var slug = given.GetValueOrDefault("--collection")?.Trim();
        if (slug is { Length: 0 }) return Usage("--collection needs the collection's link.");
        return verb switch
        {
            "restaurants add" or "restaurants remove" => Places(verb == "restaurants add", production, preview, slug!, given, Usage, output, error, environment),
            "events add" or "events remove" => Membership(verb == "events add", production, preview, slug!, given, Usage, output, error, environment),
            "update" => Update(production, preview, slug, given, Usage, output, error, environment),
            "images fetch" or "images generate" => Images(verb["images ".Length..], production, preview, slug, given, Usage, output, error, environment),
            _ => Read(verb, production, slug, given, output, error, environment)
        };
    }

    private static Standing Stand(StoredCollection item, CollectionEvents.Open open, CancellationToken cancel)
    {
        var shown = 0;
        (string Id, DateTimeOffset Start)[] missing = [];
        try
        {
            shown = open.Of(item.Draft.Events, cancel).GetAwaiter().GetResult().Events.Length;
            missing = open.Missing(item.Draft.Events, cancel).GetAwaiter().GetResult();
        }
        // A rule saved by a newer Oggio may use words this og cannot read. Its events are unknown here.
        catch (RuleProblemException) { }
        return new(item, Link(item), item.Live != null ? "published" : item.GoesLiveAt != null ? "scheduled" : "draft",
            item.Live != null && !CollectionEditor.Same(item.Live, item.Draft, NoneUsed), shown, missing);
    }

    private static string Words(Standing standing) => standing.Status switch
    {
        "published" when standing.Item.GoesLiveAt is { } at => $"published, changes scheduled {CollectionEditor.When(at)}",
        "published" => standing.ChangesWaiting ? "published, changes waiting" : "published",
        "scheduled" => $"scheduled {CollectionEditor.When(standing.Item.GoesLiveAt!.Value)}",
        _ => "draft"
    };

    private static string Chosen(EventChoice events) => events.Mode == "rule" ? "rule" : "hand-picked";

    private static string Count(int number, string one, string many) =>
        number.ToString(CultureInfo.InvariantCulture) + " " + (number == 1 ? one : many);

    private static JsonObject Summary(Standing standing) => new()
    {
        ["collection"] = standing.Slug, ["name"] = standing.Item.Draft.Name, ["status"] = standing.Status,
        ["goesLiveAt"] = standing.Item.GoesLiveAt, ["changesWaiting"] = standing.ChangesWaiting,
        ["events"] = Chosen(standing.Item.Draft.Events), ["restaurants"] = new JsonArray([.. standing.Item.Draft.RestaurantIds.Select(id => (JsonNode?)id)]), ["shown"] = standing.Shown, ["noPicture"] = standing.Missing.Length,
        ["hasHero"] = standing.HasHero
    };

    // What an export holds for one collection. An update reads the first nine and ignores the rest.
    private static JsonObject Entry(Standing standing)
    {
        var draft = standing.Item.Draft;
        return new()
        {
            ["id"] = standing.Item.Id, ["version"] = standing.Item.Version, ["name"] = draft.Name, ["tagline"] = draft.Tagline,
            ["intro"] = draft.Intro, ["slug"] = draft.Slug,
            ["hero"] = draft.Hero is { } hero ? new JsonObject { ["photoId"] = hero.PhotoId, ["alt"] = hero.Alt, ["focus"] = hero.Focus } : null,
            ["events"] = new JsonObject
            {
                ["mode"] = draft.Events.Mode, ["rule"] = draft.Events.Rule,
                ["eventIds"] = new JsonArray([.. draft.Events.EventIds.Select(id => (JsonNode?)id)])
            },
            ["restaurantIds"] = new JsonArray([.. draft.RestaurantIds.Select(id => (JsonNode?)id)]),
            ["sections"] = new JsonArray([.. draft.Sections.Select(section => (JsonNode?)CollectionFile.Section(section))]),
            ["status"] = standing.Status, ["goesLiveAt"] = standing.Item.GoesLiveAt, ["changesWaiting"] = standing.ChangesWaiting,
            ["shown"] = standing.Shown, ["noPicture"] = standing.Missing.Length, ["hasHero"] = standing.HasHero
        };
    }

    // list, show and export read the collections and write nothing to the database (L2-358).
    private static int Read(string verb, bool production, string? slug, Dictionary<string, string> given, TextWriter output,
        TextWriter error, CliEnvironment environment)
    {
        var json = given.ContainsKey("--json");
        var report = new TransferReport("collections " + verb, production ? "production" : "local", json, output, error, environment);
        Target target;
        try
        {
            target = TargetResolver.Open(production, false, environment, error, Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was read.");
        }
        using (target.Connection)
        {
            try
            {
                using var events = new EventReader(environment.Clock);
                var book = CollectionHeroStore.Read(target.Connection, target.Production)?.Book ?? new CollectionBook();
                var catalogue = ImageStore.Read(target.Connection, null, target.Production).State;
                var open = events.Read(target, catalogue, environment);
                Standing[] all = [.. book.Collections
                    .OrderByDescending(item => item.History.Count == 0 ? DateTimeOffset.MinValue : item.History[^1].At)
                    .Select(item => Stand(item, open, environment.Cancel))];
                if (verb == "list")
                {
                    if (!json) foreach (var standing in all)
                        output.WriteLine(string.Join("  ", standing.Slug, standing.Item.Draft.Name, Words(standing),
                            Chosen(standing.Item.Draft.Events), Count(standing.Shown, "event", "events"),
                            $"{standing.Missing.Length} left out for lack of a picture", standing.HasHero ? "hero" : "no hero"));
                    return report.Finish("completed", ExitCodes.Success,
                        new { collections = new JsonArray([.. all.Select(standing => (JsonNode?)Summary(standing))]) },
                        all.Length == 0 ? "No collections yet." : Count(all.Length, "collection", "collections") + ".");
                }
                if (verb == "export") return Export(all, given["--output"], report, error);
                var found = Find(book, slug!);
                if (found == null)
                {
                    error.WriteLine(NoSuchLink);
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was read.");
                }
                var shown = all.First(standing => standing.Item.Id == found.Id);
                if (!json) Show(shown, book, output);
                var entry = Entry(shown);
                entry["generatedWith"] = shown.Item.Draft.Hero is { } hero ? book.Generated.GetValueOrDefault(hero.PhotoId)?.Model : null;
                entry["history"] = new JsonArray([.. shown.Item.History.AsEnumerable().Reverse().Take(5)
                    .Select(change => (JsonNode?)new JsonObject { ["summary"] = change.Summary, ["actor"] = change.Actor, ["at"] = change.At })]);
                return report.Finish("completed", ExitCodes.Success, new { collection = entry }, "1 collection.");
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
                if (known.Exit == ExitCodes.Refused) return report.Finish("refused", known.Exit, new { }, "Nothing was read.");
            }
            // A stack trace could quote stored values.
            catch (Exception)
            {
                error.WriteLine("og could not complete the command.");
            }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was read.");
        }
    }

    private static void Show(Standing standing, CollectionBook book, TextWriter output)
    {
        var item = standing.Item;
        var draft = item.Draft;
        output.WriteLine($"{draft.Name} (oggio.ca/c/{standing.Slug})");
        output.WriteLine($"Status: {Words(standing)}");
        if (draft.Slug != standing.Slug) output.WriteLine($"Link once published: oggio.ca/c/{draft.Slug}");
        output.WriteLine($"Tagline: {draft.Tagline}");
        output.WriteLine($"Introduction: {draft.Intro}");
        output.WriteLine(draft.Events.Mode == "rule" ? $"Events: rule: {draft.Events.Rule}"
            : $"Events: hand-picked: {string.Join(", ", draft.Events.EventIds)}");
        output.WriteLine($"Families could see {Count(standing.Shown, "event", "events")} now. {standing.Missing.Length} left out for lack of a picture.");
        if (draft.Hero is not { } hero) output.WriteLine("Hero: none");
        else
        {
            var made = book.Generated.GetValueOrDefault(hero.PhotoId) is { } generated ? $", AI-generated with {generated.Model}" : "";
            output.WriteLine($"Hero: {hero.PhotoId}, keep in view: {hero.Focus}{made}");
            output.WriteLine($"Hero alt text: {hero.Alt}");
        }
        output.WriteLine("Sections:");
        for (var index = 0; index < draft.Sections.Length; index++)
        {
            var section = draft.Sections[index];
            var words = section.Kind switch
            {
                "carousel" => $"{section.Title} ({(section.Source == "query" ? section.Query : section.Source)}, up to {section.Limit})",
                "featured" => $"{section.EventId}: {section.Why}",
                _ => section.Heading
            };
            output.WriteLine($"  {index + 1}. {section.Kind}: {words}");
        }
        output.WriteLine($"Version: {item.Version}");
        output.WriteLine("History:");
        foreach (var change in item.History.AsEnumerable().Reverse().Take(5))
            output.WriteLine($"  {CollectionEditor.When(change.At)}  {change.Actor} {change.Summary}");
    }

    private static int Export(Standing[] all, string path, TransferReport report, TextWriter error)
    {
        try
        {
            using var file = new OutputFile(path);
            CollectionFile.Write(file.Stream, all.Select(Entry));
            file.Publish();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("The output file could not be created. An existing file is never replaced.");
            return report.Finish("failed", ExitCodes.Failed, new { collections = 0 }, "Export failed.");
        }
        foreach (var standing in all) report.Progress($"collection {standing.Slug}  version {standing.Item.Version}");
        return report.Finish("completed", ExitCodes.Success, new { collections = all.Length },
            Count(all.Length, "collection", "collections") + " written.");
    }

    // update saves what an edited export says with the editor's own rules (L2-359).
    private static int Update(bool production, bool preview, string? slug, Dictionary<string, string> given, Func<string, int> usage,
        TextWriter output, TextWriter error, CliEnvironment environment)
    {
        var publish = given.ContainsKey("--publish");
        var schedule = given.GetValueOrDefault("--schedule");
        if (publish && schedule != null) return usage("Use --publish or --schedule, not both.");
        if ((publish || schedule != null) && slug == null)
            return usage("Publishing or scheduling needs --collection, so that only the collection you name goes live.");
        DateTimeOffset? time = null;
        if (schedule != null)
        {
            if (!DateTime.TryParseExact(schedule, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
                return usage("--schedule needs a time on Toronto's clock, such as 2027-01-09T07:00.");
            try { time = CollectionEditor.Time(local, environment.Clock.GetUtcNow()); }
            catch (CollectionFieldException early) { return usage("--schedule: " + early.Message); }
        }
        if (!File.Exists(given["--input"])) return usage("--input names no file.");
        var (entries, problems) = CollectionFile.Read(given["--input"]);
        if (problems.Count > 0)
        {
            foreach (var (path, code) in problems.Take(100)) error.WriteLine($"{path}  {code}");
            if (problems.Count > 100) error.WriteLine($"{problems.Count - 100} more problems are not listed.");
            error.WriteLine("The collections file is invalid. Nothing was changed.");
            return ExitCodes.Usage;
        }

        var report = new TransferReport("collections update", production ? "production" : "local", given.ContainsKey("--json"),
            output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var changes = new List<Change>();
            object Counts() => new
            {
                selected = changes.Count,
                changed = changes.Count(change => change.Result is "changed" or "published" or "scheduled"),
                unchanged = changes.Count(change => change.Result == "unchanged"),
                planned = changes.Count(change => change.Result.StartsWith("would", StringComparison.Ordinal)),
                collections = changes.Select(change => new
                {
                    collection = change.Collection, result = change.Result, change = change.Detail, goesLiveAt = change.GoesLiveAt
                })
            };
            try
            {
                return Save(target, entries, slug, publish || time != null, time, preview, changes, report, Counts, error, environment);
            }
            catch (CommitUnknownException)
            {
                error.WriteLine("The connection was lost while saving, so the outcome is unknown. Run the same command with --dry-run:");
                error.WriteLine("collections that were saved show as unchanged.");
                return report.Finish("unknown", ExitCodes.Failed, Counts(), "The outcome is unknown.");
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
                if (known.Exit == ExitCodes.Refused)
                {
                    changes.Clear();
                    return report.Finish("refused", known.Exit, Counts(), "Nothing was changed.");
                }
            }
            // A stack trace could quote stored or input values.
            catch (Exception)
            {
                error.WriteLine("og could not complete the command.");
            }
            changes.Clear();
            return report.Finish("failed", ExitCodes.Failed, Counts(), "Nothing was changed.");
        }
    }

    private static int Save(Target target, CollectionFileEntry[] entries, string? slug, bool publishing, DateTimeOffset? time, bool preview,
        List<Change> changes, TransferReport report, Func<object> counts, TextWriter error, CliEnvironment environment)
    {
        int Stop(string outcome, int exit)
        {
            changes.Clear();
            return report.Finish(outcome, exit, counts(), "Nothing was changed.");
        }

        if (publishing && !CollectionEditStore.May(target.Connection, target.Production, CollectionEditStore.Publish))
        {
            error.WriteLine("Publishing or scheduling from og needs the role oggio_collection_publisher.");
            return Stop("refused", ExitCodes.Refused);
        }
        using var events = new EventReader(environment.Clock);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            changes.Clear();
            var copy = CollectionHeroStore.Read(target.Connection, target.Production);
            var book = copy?.Book ?? new CollectionBook();
            var catalogue = ImageStore.Read(target.Connection, null, target.Production).State;
            var open = events.Read(target, catalogue, environment);
            var covers = CollectionFacts.Covers(catalogue);
            var chosen = entries;
            if (slug != null)
            {
                if (Find(book, slug) is not { } named)
                {
                    error.WriteLine(NoSuchLink);
                    return Stop("invalid", ExitCodes.Usage);
                }
                chosen = [.. entries.Where(entry => entry.Id == named.Id)];
                if (chosen.Length == 0)
                {
                    error.WriteLine("The file has no collection with that link. Export again, or leave out --collection.");
                    return Stop("invalid", ExitCodes.Usage);
                }
            }

            var now = environment.Clock.GetUtcNow();
            var different = false;
            foreach (var entry in chosen)
            {
                environment.Cancel.ThrowIfCancellationRequested();
                var index = book.Collections.FindIndex(item => item.Id == entry.Id);
                if (index < 0)
                {
                    error.WriteLine($"No collection has the ID {entry.Id}. It may have been deleted. Export again.");
                    return Stop("invalid", ExitCodes.Usage);
                }
                var stored = book.Collections[index];
                var link = Link(stored);
                // A copy exported before someone else's change is never laid over it (L2-359 criterion 3).
                int Stale()
                {
                    error.WriteLine(stored.History.Count == 0 ? $"collection {link}  stale  It changed after this file was exported."
                        : $"collection {link}  stale  {stored.History[^1].Actor} {stored.History[^1].Summary} on {CollectionEditor.When(stored.History[^1].At)}, after this file was exported.");
                    error.WriteLine("Export again and make your changes there. Nothing was changed.");
                    return Stop("invalid", ExitCodes.Usage);
                }

                StoredCollection? next;
                try
                {
                    var words = CollectionEditor.Checked(entry.Details);
                    var rule = CollectionEditor.Rule(entry.Details.Mode, entry.Details.Rule);
                    next = CollectionEditor.Apply(stored, book, entry.Details, words, rule, publishing, time, open, NoneUsed, kept => kept,
                        photo => Task.FromResult(Guid.TryParseExact(photo, "N", out _) &&
                            (book.Uploads.ContainsKey(photo) || book.Uses(photo) || covers.Contains(photo))),
                        Actor, now, environment.Cancel).GetAwaiter().GetResult();
                }
                catch (CollectionFieldException broken)
                {
                    if (entry.Version != stored.Version) return Stale();
                    error.WriteLine($"collection {link}  {broken.Field}  {broken.Message}");
                    return Stop("invalid", ExitCodes.Usage);
                }
                if (next == null)
                {
                    changes.Add(new(link, "unchanged"));
                    continue;
                }
                if (entry.Version != stored.Version) return Stale();
                // A scheduled draft goes live on its own, so a change to it is a change to what families will see.
                if (stored.GoesLiveAt != null && !publishing)
                {
                    error.WriteLine($"collection {link} is scheduled to go live, so a change to it would reach families unreviewed. " +
                        "Name it with --collection and add --schedule or --publish, or unschedule it in Oggio Admin first.");
                    return Stop("refused", ExitCodes.Refused);
                }
                book.Collections[index] = next;
                different = true;
                var result = !ReferenceEquals(next.Live, stored.Live) ? "publish"
                    : next.GoesLiveAt != null && next.GoesLiveAt != stored.GoesLiveAt ? "schedule" : "change";
                changes.Add(new(link, preview ? "would " + result : result == "change" ? "changed" : result + (result == "publish" ? "ed" : "d"),
                    string.Join("; ", next.History.Skip(stored.History.Count).Select(change => change.Summary)), next.GoesLiveAt));
            }

            void Lines()
            {
                foreach (var change in changes)
                    report.Progress($"collection {change.Collection}  {change.Result}{(change.Detail is { Length: > 0 } detail ? "  " + detail : "")}");
            }
            if (preview || !different)
            {
                Lines();
                return report.Finish("completed", ExitCodes.Success, counts(), Sentence(changes) +
                    (preview ? " Preview only. Nothing was changed." : " Nothing was changed."));
            }
            environment.Fault?.Invoke("collections.prepared");
            if (CollectionEditStore.Save(target.Connection, target.Production, book, copy!.Version, publishing, environment.Cancel))
            {
                Lines();
                if (!publishing) report.Progress("Families see these changes once each collection is published.");
                return report.Finish("completed", ExitCodes.Success, counts(), Sentence(changes) + " Saved.");
            }
        }
        error.WriteLine("The collections kept changing while og saved. Nothing was changed. Run the command again.");
        return Stop("failed", ExitCodes.Failed);
    }

    /// <summary>One hand-picked collection that lists events being removed.</summary>
    internal sealed record Dropped(string Collection, string[] Events, string[] Featured, bool Scheduled);

    /// <summary>
    /// Finds the hand-picked collections that list any of the events and, unless previewing, saves their drafts without them
    /// (L2-371). A scheduled collection is left alone, because its schedule publishes the draft it has: the event is gone from
    /// the catalogue, so families do not see it. Sections that feature an event are named and left as they are.
    /// </summary>
    internal static Dropped[] DropEvents(Target target, string[] ids, bool preview, CliEnvironment environment)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var copy = CollectionHeroStore.Read(target.Connection, target.Production);
            if (copy == null) return [];
            var book = copy.Book;
            var found = new List<Dropped>();
            var now = environment.Clock.GetUtcNow();
            foreach (var stored in book.Collections.ToArray())
            {
                var draft = stored.Draft;
                string[] listed = draft.Events.Mode == "rule" ? [] : [.. draft.Events.EventIds.Where(ids.Contains)];
                string[] featured = [.. draft.Sections.Where(section => section.Kind == "featured" && section.EventId != null && ids.Contains(section.EventId))
                    .Select(section => section.EventId!)];
                if (listed.Length == 0 && featured.Length == 0) continue;
                var scheduled = stored.GoesLiveAt != null;
                found.Add(new(Link(stored), listed, featured, scheduled && listed.Length > 0));
                if (listed.Length == 0 || scheduled) continue;
                book.Collections[book.Collections.FindIndex(item => item.Id == stored.Id)] = stored with
                {
                    Version = stored.Version + 1,
                    Draft = draft with { Events = draft.Events with { EventIds = [.. draft.Events.EventIds.Where(id => !ids.Contains(id))] } },
                    History = [.. stored.History, new("changed the events", Actor, now)]
                };
            }
            if (preview || !found.Any(drop => drop.Events.Length > 0 && !drop.Scheduled)) return [.. found];
            if (CollectionEditStore.Save(target.Connection, target.Production, book, copy.Version, false, environment.Cancel)) return [.. found];
        }
        throw new InvalidDataException("The collections kept changing while og saved. Nothing was changed. Run the command again.");
    }

    private sealed record Member(string Event, string Result);

    // events add and remove change which events a hand-picked collection lists, with the editor's own rules (L2-372).
    private static int Membership(bool adding, bool production, bool preview, string slug, Dictionary<string, string> given,
        Func<string, int> usage, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        string[] ids = [.. given["--event"].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)];
        if (ids.Length == 0) return usage("--event needs at least one event ID.");
        if (ids.Length > CollectionEvents.MostPicked) return usage($"Name at most {CollectionEvents.MostPicked} events.");
        var report = new TransferReport(adding ? "collections events add" : "collections events remove", production ? "production" : "local",
            given.ContainsKey("--json"), output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var results = new List<Member>();
            object Counts() => new
            {
                selected = ids.Length,
                changed = results.Count(member => member.Result is "added" or "removed"),
                unchanged = results.Count(member => member.Result == "unchanged"),
                planned = results.Count(member => member.Result.StartsWith("would", StringComparison.Ordinal)),
                events = results.Select(member => new { @event = member.Event, result = member.Result })
            };
            int Stop(string outcome, int exit)
            {
                results.Clear();
                return report.Finish(outcome, exit, Counts(), "Nothing was changed.");
            }
            return Guarded(report, Counts, error, "events that were saved show as unchanged.", () =>
            {
                if (!preview && !CollectionEditStore.May(target.Connection, target.Production, "dbo.SaveCollectionEdits"))
                {
                    error.WriteLine("Changing a collection's events needs the role oggio_collection_writer.");
                    return Stop("refused", ExitCodes.Refused);
                }
                using var events = new EventReader(environment.Clock);
                for (var attempt = 0; attempt < Attempts; attempt++)
                {
                    results.Clear();
                    var copy = CollectionHeroStore.Read(target.Connection, target.Production);
                    var book = copy?.Book ?? new CollectionBook();
                    if (Find(book, slug) is not { } stored)
                    {
                        error.WriteLine(NoSuchLink);
                        return Stop("invalid", ExitCodes.Usage);
                    }
                    var draft = stored.Draft;
                    if (draft.Events.Mode == "rule")
                    {
                        error.WriteLine($"Collection {Link(stored)} chooses its events by a rule. Change the rule in Oggio Admin.");
                        return Stop("invalid", ExitCodes.Usage);
                    }
                    if (stored.GoesLiveAt != null)
                    {
                        error.WriteLine($"Collection {Link(stored)} is scheduled to go live, so a change to it would reach families unreviewed. " +
                            "Unschedule it in Oggio Admin first.");
                        return Stop("refused", ExitCodes.Refused);
                    }
                    var catalogue = ImageStore.Read(target.Connection, null, target.Production).State;
                    var open = events.Read(target, catalogue, environment);
                    string[] current = draft.Events.EventIds;
                    string[] fresh = [.. ids.Where(id => !current.Contains(id))];
                    string[] next;
                    if (adding)
                    {
                        var lacking = open.Missing(new("picked", fresh), environment.Cancel).GetAwaiter().GetResult()
                            .Select(missing => missing.Id).ToHashSet();
                        var unusable = fresh.Where(id => !open.Shows(id)).ToArray();
                        if (unusable.Length > 0)
                        {
                            foreach (var id in unusable)
                                error.WriteLine(lacking.Contains(id)
                                    ? $"event {id}  has no described picture, so the collection could not show it. Add one with og events images, then add it here."
                                    : $"event {id}  is not a published event that has yet to end.");
                            return Stop("invalid", ExitCodes.Usage);
                        }
                        next = [.. current, .. fresh];
                    }
                    else next = [.. current.Where(id => !ids.Contains(id))];
                    foreach (var id in ids)
                        results.Add(new(id, current.Contains(id) == adding ? "unchanged"
                            : preview ? (adding ? "would add" : "would remove") : adding ? "added" : "removed"));
                    void Lines()
                    {
                        foreach (var member in results) report.Progress($"event {member.Event}  {member.Result}");
                    }
                    if (preview || next.SequenceEqual(current))
                    {
                        Lines();
                        return report.Finish("completed", ExitCodes.Success, Counts(),
                            $"{Sentence(results)}{(preview ? " Preview only." : "")} Nothing was changed.");
                    }

                    var now = environment.Clock.GetUtcNow();
                    StoredCollection? saved;
                    try
                    {
                        if (adding)
                        {
                            var edit = new CollectionEdit(draft.Name, draft.Tagline, draft.Intro, draft.Slug, draft.Hero, "picked",
                                draft.Events.Rule, next, draft.Sections);
                            saved = CollectionEditor.Apply(stored, book, edit, CollectionEditor.Checked(edit),
                                CollectionEditor.Rule("picked", draft.Events.Rule), false, null, open, NoneUsed, kept => kept,
                                _ => Task.FromResult(true), Actor, now, environment.Cancel).GetAwaiter().GetResult();
                        }
                        // Removing never needs the editor's checks, and an event that is no longer shown must be removable too.
                        else saved = stored with
                        {
                            Version = stored.Version + 1,
                            Draft = draft with { Events = draft.Events with { EventIds = next } },
                            History = [.. stored.History, new("changed the events", Actor, now)]
                        };
                    }
                    catch (CollectionFieldException broken)
                    {
                        error.WriteLine($"collection {Link(stored)}  {broken.Field}  {broken.Message}");
                        return Stop("invalid", ExitCodes.Usage);
                    }
                    if (saved == null)
                    {
                        for (var at = 0; at < results.Count; at++) results[at] = results[at] with { Result = "unchanged" };
                        Lines();
                        return report.Finish("completed", ExitCodes.Success, Counts(), Sentence(results) + " Nothing was changed.");
                    }
                    book.Collections[book.Collections.FindIndex(item => item.Id == stored.Id)] = saved;
                    environment.Fault?.Invoke("collections.prepared");
                    if (CollectionEditStore.Save(target.Connection, target.Production, book, copy!.Version, false, environment.Cancel))
                    {
                        Lines();
                        report.Progress("Families see this change once the collection is published.");
                        return report.Finish("completed", ExitCodes.Success, Counts(), Sentence(results) + " Saved.");
                    }
                }
                error.WriteLine("The collections kept changing while og saved. Nothing was changed. Run the command again.");
                return Stop("failed", ExitCodes.Failed);
            });
        }
    }

    // restaurants add and remove change which restaurants a collection's draft lists (L2-383 criterion 8).
    private static int Places(bool adding, bool production, bool preview, string slug, Dictionary<string, string> given,
        Func<string, int> usage, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        string[] keys = [.. given["--restaurant"].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal)];
        if (keys.Length == 0) return usage("--restaurant needs at least one restaurant link.");
        if (keys.Length > CollectionEditor.MostRestaurants) return usage($"Name at most {CollectionEditor.MostRestaurants} restaurants.");
        var name = adding ? "collections restaurants add" : "collections restaurants remove";
        var report = new TransferReport(name, production ? "production" : "local", given.ContainsKey("--json"), output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, Probe(production) + "; " + RestaurantCommands.Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var results = new List<Member>();
            object Counts() => new
            {
                selected = keys.Length,
                changed = results.Count(member => member.Result is "added" or "removed"),
                unchanged = results.Count(member => member.Result == "unchanged"),
                planned = results.Count(member => member.Result.StartsWith("would", StringComparison.Ordinal)),
                restaurants = results.Select(member => new { restaurant = member.Event, result = member.Result })
            };
            int Stop(string outcome, int exit)
            {
                results.Clear();
                return report.Finish(outcome, exit, Counts(), "Nothing was changed.");
            }
            return Guarded(report, Counts, error, "restaurants that were saved show as unchanged.", () =>
            {
                if (!preview && !CollectionEditStore.May(target.Connection, target.Production, "dbo.SaveCollectionEdits"))
                {
                    error.WriteLine("Changing a collection's restaurants needs the role oggio_collection_writer.");
                    return Stop("refused", ExitCodes.Refused);
                }
                var named = RestaurantCommands.Resolve(target, keys);
                // Removing also works on one that is gone, as the editor does; adding needs one that exists.
                if (adding && named.Any(x => x.Id is null))
                {
                    foreach (var x in named.Where(x => x.Id is null)) error.WriteLine($"restaurant {x.Key}  is not a restaurant. Copy its link from og restaurants list.");
                    return Stop("invalid", ExitCodes.Usage);
                }
                for (var attempt = 0; attempt < Attempts; attempt++)
                {
                    results.Clear();
                    var copy = CollectionHeroStore.Read(target.Connection, target.Production);
                    var book = copy?.Book ?? new CollectionBook();
                    if (Find(book, slug) is not { } stored)
                    {
                        error.WriteLine(NoSuchLink);
                        return Stop("invalid", ExitCodes.Usage);
                    }
                    if (stored.GoesLiveAt != null)
                    {
                        error.WriteLine($"Collection {Link(stored)} is scheduled to go live, so a change to it would reach families unreviewed. Unschedule it in Oggio Admin first.");
                        return Stop("refused", ExitCodes.Refused);
                    }
                    var current = stored.Draft.RestaurantIds;
                    var ids = named.Where(x => x.Id != null).Select(x => x.Id!).ToArray();
                    string[] next = adding ? [.. current, .. ids.Where(id => !current.Contains(id))] : [.. current.Where(id => !ids.Contains(id))];
                    if (next.Length > CollectionEditor.MostRestaurants)
                    {
                        error.WriteLine($"A collection holds at most {CollectionEditor.MostRestaurants} restaurants.");
                        return Stop("invalid", ExitCodes.Usage);
                    }
                    foreach (var x in named)
                        results.Add(new(x.Slug ?? x.Key, x.Id is null || current.Contains(x.Id) != adding ? "unchanged"
                            : preview ? (adding ? "would add" : "would remove") : adding ? "added" : "removed"));
                    void Lines()
                    {
                        foreach (var member in results) report.Progress($"restaurant {member.Event}  {member.Result}");
                    }
                    if (preview || next.SequenceEqual(current))
                    {
                        Lines();
                        return report.Finish("completed", ExitCodes.Success, Counts(), $"{Sentence(results)}{(preview ? " Preview only." : "")} Nothing was changed.");
                    }
                    var saved = stored with
                    {
                        Version = stored.Version + 1,
                        Draft = stored.Draft with { RestaurantIds = next },
                        History = [.. stored.History, new("changed the restaurants", Actor, environment.Clock.GetUtcNow())]
                    };
                    book.Collections[book.Collections.FindIndex(item => item.Id == stored.Id)] = saved;
                    if (CollectionEditStore.Save(target.Connection, target.Production, book, copy!.Version, false, environment.Cancel))
                    {
                        Lines();
                        report.Progress("Families see this change once the collection is published.");
                        return report.Finish("completed", ExitCodes.Success, Counts(), Sentence(results) + " Saved.");
                    }
                }
                error.WriteLine("The collections kept changing while og saved. Nothing was changed. Run the command again.");
                return Stop("failed", ExitCodes.Failed);
            });
        }
    }

    private static string Sentence(List<Member> results)
    {
        var parts = new[] { "added", "removed", "would add", "would remove", "unchanged" }
            .Select(result => (Result: result, Count: results.Count(member => member.Result == result)))
            .Where(part => part.Count > 0).Select(part => $"{part.Count} {part.Result.Replace("would ", "to ", StringComparison.Ordinal)}");
        var text = string.Join(", ", parts);
        return text.Length == 0 ? "No events." : char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }

    /// <summary>Runs the work on an open database and turns each failure into its message and exit code.</summary>
    internal static int Guarded(TransferReport report, Func<object> counts, TextWriter error, string unknownHint, Func<int> work)
    {
        try
        {
            return work();
        }
        catch (CommitUnknownException)
        {
            error.WriteLine("The connection was lost while saving, so the outcome is unknown. Run the same command with --dry-run:");
            error.WriteLine(unknownHint);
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

    private static string Sentence(List<Change> changes)
    {
        var parts = new[] { "published", "scheduled", "changed", "would publish", "would schedule", "would change", "unchanged" }
            .Select(result => (Result: result, Count: changes.Count(change => change.Result == result)))
            .Where(part => part.Count > 0).Select(part => $"{part.Count} {part.Result.Replace("would ", "to ", StringComparison.Ordinal)}");
        var text = string.Join(", ", parts);
        return text.Length == 0 ? "No collections." : char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }

    /// <summary>One chosen collection and the events it leaves out for lack of a picture before the run.</summary>
    private sealed record Gaps(string Collection, (string Id, DateTimeOffset Start)[] Missing);

    // images gives a collection's events without a picture one through og events images (L2-361).
    private static int Images(string verb, bool production, bool preview, string? slug, Dictionary<string, string> given,
        Func<string, int> usage, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        var all = given.ContainsKey("--all");
        if (all == (slug != null)) return usage("Choose exactly one of --collection or --all.");
        if (given.ContainsKey("--include-drafts") && !all) return usage("Use --include-drafts with --all.");
        if (!given.ContainsKey("--missing-only"))
            return usage("og only fills in events that have no picture. Add --missing-only.");
        int? limit = null;
        if (given.TryGetValue("--limit", out var limitText))
        {
            if (!int.TryParse(limitText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed is < 1 or > EventImages.MaximumLimit)
                return usage($"--limit must be a whole number from 1 to {EventImages.MaximumLimit}.");
            limit = parsed;
        }
        var generating = verb == "generate";
        if (generating && limit == null)
            return usage("Generating needs --limit, so that a run cannot cost more than you expect.");
        var template = given.GetValueOrDefault("--prompt-template");
        if (template != null && !EventImages.ValidTemplate(template))
            return usage("--prompt-template needs {title} and at most 1,000 characters.");

        var report = new TransferReport("collections images " + verb, production ? "production" : "local", given.ContainsKey("--json"),
            output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        var key = environment.Configuration(NanoBanana.KeyName);
        if (generating && !preview && string.IsNullOrWhiteSpace(key))
        {
            error.WriteLine($"Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set {NanoBanana.KeyName}.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try
        {
            target = TargetResolver.Open(production, !preview, environment, error, ImageStore.Probe(production) + "; " + Probe(production));
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            var outcomes = new List<EventImages.Outcome>();
            var gaps = new List<Gaps>();
            // An event that gains a described picture is no longer left out. A preview counts those it would gain.
            int After(Gaps gap)
            {
                var pictured = outcomes.Where(outcome => outcome.Result is "added" or "would add" or "would generate")
                    .Select(outcome => outcome.Event).ToHashSet(StringComparer.Ordinal);
                return gap.Missing.Count(missing => !pictured.Contains(missing.Id));
            }
            object Counts()
            {
                var counts = JsonSerializer.SerializeToNode(EventImages.Counts(outcomes, generating))!.AsObject();
                counts["collections"] = new JsonArray([.. gaps.Select(gap => (JsonNode?)new JsonObject
                {
                    ["collection"] = gap.Collection, ["noPictureBefore"] = gap.Missing.Length, ["noPictureAfter"] = After(gap)
                })]);
                return counts;
            }
            void Lines()
            {
                foreach (var gap in gaps)
                    report.Progress($"collection {gap.Collection}  left out for lack of a picture: {gap.Missing.Length} before, {After(gap)} after");
            }
            return EventImages.Guarded(report, Counts, error, () =>
            {
                // Pictures are saved through the procedures of og events images, which the image writer runs (L2-362).
                if (!CollectionEditStore.May(target.Connection, target.Production, "dbo.SaveEventImages"))
                {
                    error.WriteLine("Adding pictures to events needs the role oggio_image_writer as well.");
                    return report.Finish("refused", ExitCodes.Refused, Counts(), "Nothing was changed.");
                }
                using var events = new EventReader(environment.Clock);
                var book = CollectionHeroStore.Read(target.Connection, target.Production)?.Book ?? new CollectionBook();
                var catalogue = ImageStore.Read(target.Connection, null, target.Production).State;
                var open = events.Read(target, catalogue, environment);
                StoredCollection[] chosen;
                if (slug == null)
                    chosen = [.. book.Collections.Where(item => item.Live != null || item.GoesLiveAt != null || given.ContainsKey("--include-drafts"))];
                else if (Find(book, slug) is { } named) chosen = [named];
                else
                {
                    error.WriteLine(NoSuchLink);
                    return report.Finish("invalid", ExitCodes.Usage, Counts(), "Nothing was changed.");
                }
                foreach (var item in chosen)
                {
                    var standing = Stand(item, open, environment.Cancel);
                    gaps.Add(new(standing.Slug, standing.Missing));
                }
                string[] ids = [.. gaps.SelectMany(gap => gap.Missing).DistinctBy(missing => missing.Id)
                    .OrderBy(missing => missing.Start).ThenBy(missing => missing.Id, StringComparer.Ordinal)
                    .Take(limit ?? EventImages.FetchDefault).Select(missing => missing.Id)];
                if (ids.Length == 0)
                {
                    Lines();
                    return report.Finish("completed", ExitCodes.Success, Counts(),
                        chosen.Length == 0 ? "No collections to fill. Nothing was changed." : "No event is left out for lack of a picture. Nothing was changed.");
                }
                ImageRequest[] requests = [.. ids.Select(id => new ImageRequest(id, generating ? "generated" : "listing", null, null, false, template))];
                return EventImages.Apply("apply", target, given, requests, null, false, null, false, template, key, preview, outcomes,
                    report, Counts, error, environment, Lines);
            });
        }
    }
}
