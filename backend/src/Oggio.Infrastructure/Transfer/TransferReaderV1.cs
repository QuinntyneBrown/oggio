using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure.Transfer;

/// <summary>
/// Reads a whole version 1 event file, one listing at a time. It never follows a link or runs anything
/// in the file. Problems accumulate so one run reports them all. A syntax error ends the reading.
/// </summary>
public sealed class TransferReaderV1
{
    private const int Listed = 100;
    private readonly JsonStream json;
    private readonly DateTimeOffset now;
    private readonly ITransferSink? sink;
    private readonly CancellationToken cancel;
    private readonly List<Issue> issues = [];
    private long read, errors;

    private TransferReaderV1(Stream input, DateTimeOffset now, ITransferSink? sink, CancellationToken cancel) =>
        (json, this.now, this.sink, this.cancel) = (new(input), now, sink, cancel);

    public static ValidationResult Read(Stream input, DateTimeOffset now, ITransferSink? sink = null, CancellationToken cancel = default)
    {
        var reader = new TransferReaderV1(input, now, sink, cancel);
        try { reader.Document(); }
        catch (JsonException) { reader.Report("$", "syntax"); }
        // Text that is not valid UTF-8 is found only when it is read.
        catch (InvalidOperationException) { reader.Report("$", "syntax"); }
        return new(reader.read, reader.errors, reader.issues);
    }

    private void Report(string path, string code)
    {
        if (++errors <= Listed) issues.Add(new(path, code));
    }

    private void Document()
    {
        if (json.Peek() != JsonTokenType.StartObject)
        {
            json.Value();
            Report("$", "type");
        }
        else
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var ordinal = 0;
            json.Next(out _);
            while (json.Next(out var name) == JsonTokenType.PropertyName)
            {
                ordinal++;
                if (name is not ("schemaVersion" or "feeds" or "tags"))
                {
                    Report("$", $"unknown_member #{ordinal}");
                    json.Value();
                }
                else if (!seen.Add(name))
                {
                    Report("$", "duplicate_property");
                    json.Value();
                }
                else if (name == "feeds") Feeds();
                else if (name == "tags") Tags(json.Value());
                else if (json.Value() is not { ValueKind: JsonValueKind.Number } version ||
                         !version.TryGetInt32(out var number) || number != 1)
                    Report("$.schemaVersion", "unsupported_version");
            }
            foreach (var name in new[] { "schemaVersion", "feeds" })
                if (!seen.Contains(name)) Report($"$.{name}", "missing");
        }
        // Anything after the document is a syntax error.
        while (json.Next(out _) != JsonTokenType.None) { }
    }

    // Staff's tags by event ID (L2-397 criterion 6). Optional, so that a file from before tags is still read.
    private void Tags(JsonElement list)
    {
        if (list.ValueKind != JsonValueKind.Array)
        {
            Report("$.tags", "type");
            return;
        }
        var index = -1;
        foreach (var entry in list.EnumerateArray())
        {
            var path = $"$.tags[{++index}]";
            if (entry.ValueKind != JsonValueKind.Object || entry.EnumerateObject().Count() != 2 ||
                !entry.TryGetProperty("event", out var id) || id.ValueKind != JsonValueKind.String || id.GetString() is not { Length: > 0 and <= 64 } ||
                !entry.TryGetProperty("tags", out var tags) || tags.ValueKind != JsonValueKind.Array ||
                tags.EnumerateArray().Any(tag => tag.ValueKind != JsonValueKind.String))
            {
                Report(path, "type");
                continue;
            }
            var named = tags.EnumerateArray().Select(tag => TagRules.Clean(tag.GetString()!)).ToArray();
            if (named.Any(tag => TagRules.Problem(tag) != null)) Report($"{path}.tags", "tag");
            else sink?.Tags(id.GetString()!, [.. named.DistinctBy(TagRules.Key)]);
        }
    }

    // Consumes a value of the wrong kind, so reading can continue after it.
    private bool Opens(JsonTokenType expected, string path)
    {
        if (json.Peek() == expected)
        {
            json.Next(out _);
            return true;
        }
        json.Value();
        Report(path, "type");
        return false;
    }

    private void Feeds()
    {
        if (!Opens(JsonTokenType.StartArray, "$.feeds")) return;
        for (var index = 0; json.Peek() != JsonTokenType.EndArray; index++) Feed(index);
        json.Next(out _);
    }

    private void Feed(int index)
    {
        var path = $"$.feeds[{index}]";
        if (!Opens(JsonTokenType.StartObject, path)) return;
        var members = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        // Kept until the check time is known, which may follow the listings.
        var observed = new List<(int Listing, string Field, DateTimeOffset At)>();
        var listed = false;
        var ordinal = 0;
        while (json.Next(out var name) == JsonTokenType.PropertyName)
        {
            ordinal++;
            if (name is not ("Source" or "Format" or "CheckedAt" or "GeneratedAt" or "Listings"))
            {
                Report(path, $"unknown_member #{ordinal}");
                json.Value();
            }
            else if (name == "Listings" ? listed : members.ContainsKey(name))
            {
                Report(path, "duplicate_property");
                json.Value();
            }
            else if (name == "Listings")
            {
                listed = true;
                Listings(index, $"{path}.Listings", observed);
            }
            else members[name] = json.Value();
        }
        foreach (var name in new[] { "Source", "Format", "CheckedAt" })
            if (!members.ContainsKey(name)) Report($"{path}.{name}", "missing");
        if (!listed) Report($"{path}.Listings", "missing");

        var source = "";
        if (members.TryGetValue("Source", out var address))
            if (address.ValueKind == JsonValueKind.String && Facts.PublicLink(address.GetString())) source = address.GetString()!;
            else Report($"{path}.Source", "link");
        string? format = null;
        if (members.TryGetValue("Format", out var kind) && kind.ValueKind != JsonValueKind.Null)
            if (kind.ValueKind == JsonValueKind.String) format = kind.GetString();
            else Report($"{path}.Format", "type");
        var checkedAt = Moment(members, "CheckedAt", path, now);
        // The refresh job allows the same small difference between a publisher's clock and ours.
        var generated = members.TryGetValue("GeneratedAt", out var sent) && sent.ValueKind != JsonValueKind.Null
            ? Moment(members, "GeneratedAt", path, now.AddMinutes(5)) : null;
        if (checkedAt is not { } check) return;
        foreach (var (listing, field, at) in observed)
            if (at > check) Report($"{path}.Listings[{listing}].{field}", "after_check");
        sink?.Feed(new(index, source, format, check, generated));
    }

    private DateTimeOffset? Moment(Dictionary<string, JsonElement> members, string name, string path, DateTimeOffset latest)
    {
        if (!members.TryGetValue(name, out var value)) return null;
        if (!ListingShape.Time(value, out var time)) Report($"{path}.{name}", "offset");
        else if (time > latest) Report($"{path}.{name}", "future");
        else return time;
        return null;
    }

    private void Listings(int feed, string path, List<(int, string, DateTimeOffset)> observed)
    {
        if (!Opens(JsonTokenType.StartArray, path)) return;
        for (var index = 0; json.Peek() != JsonTokenType.EndArray; index++)
        {
            cancel.ThrowIfCancellationRequested();
            read++;
            var at = $"{path}[{index}]";
            var value = json.Value();
            if (!ListingShape.Check(value, ListingShape.Listing, at, Report)) continue;
            var item = value.Deserialize<Listing>()!;
            var passed = true;
            foreach (var (field, code) in ListingRules.Check(item).Concat(FileRules(item, now)))
            {
                passed = false;
                Report($"{at}.{field}", code);
            }
            if (item.VerifiedAt is { } verified) observed.Add((index, nameof(item.VerifiedAt), verified));
            if (item.DetailCheckedAt is { } detail) observed.Add((index, nameof(item.DetailCheckedAt), detail));
            if (passed) sink?.Listing(feed, index, item);
        }
        json.Next(out _);
    }

    // What a file must satisfy beyond a stored snapshot, which only trusted adapters write.
    private static IEnumerable<(string, string)> FileRules(Listing item, DateTimeOffset now)
    {
        if (item.Title is { Length: > 0 } && string.IsNullOrWhiteSpace(item.Title)) yield return (nameof(item.Title), "text");
        if (item.Venue is { Length: > 0 } && string.IsNullOrWhiteSpace(item.Venue)) yield return (nameof(item.Venue), "text");
        if (item.Sources < 1) yield return (nameof(item.Sources), "source_count");
        if (item.BirthToMonths < 0) yield return (nameof(item.BirthToMonths), "ages");
        if (item.ProgrammeWindow is { } window && window.End <= window.Start) yield return (nameof(item.ProgrammeWindow), "programme");
        if (item.Facility?.CheckedAt > now) yield return ("Facility.CheckedAt", "future");
        if (item.Supervision is { } care && care.Bands.Any(b => b.ThroughAge < 0 || b.ChildrenPerCaregiver <= 0))
            yield return ("Supervision.Bands", "supervision");
    }
}
