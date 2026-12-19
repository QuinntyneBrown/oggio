using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>
/// og tags: lists the tags staff put on events, restaurants and films, adds or removes them on one item (L2-397), and
/// renames or deletes a tag on every item (L2-401). Reading needs <c>oggio_tag_reader</c> in production and changing
/// needs <c>oggio_tag_writer</c>.
/// </summary>
internal static class TagCommands
{
    private const string Actor = "og";
    private const string Procedure = "dbo.SetItemTags";
    private const string RenameProcedure = "dbo.RenameItemTag";
    private const string DeleteProcedure = "dbo.DeleteItemTag";
    /// <summary>The revision row every replica of the API reads to learn that tags changed.</summary>
    private const string Revision = "item-tags";

    internal sealed record Tag(string Kind, string Item, string Key, string Label, long Ticks);
    private sealed record Item(string Id, string Name);

    internal static string Probe(bool production) => production
        ? "SELECT TOP 0 Kind, ItemId, [Key], Label, AddedTicks FROM dbo.ItemTags"
        : "SELECT Kind, ItemId, Key, Label, AddedTicks FROM ItemTags LIMIT 0";

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var verb = command.Name["tags ".Length..];
        int Usage(string message)
        {
            error.WriteLine(message);
            error.WriteLine("Run og --help for commands and examples.");
            return ExitCodes.Usage;
        }

        // Every flag is settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage("Choose exactly one of --local or --production.");
        var json = given.ContainsKey("--json");
        if (verb is "rename" or "delete") return Everywhere(verb, production, json, given, output, error, environment, Usage);
        var kind = given.GetValueOrDefault("--kind")?.Trim();
        var named = given.GetValueOrDefault("--item")?.Trim();
        if (given.ContainsKey("--kind") != given.ContainsKey("--item")) return Usage("Name one item with both --kind and --item.");
        if (kind != null && !TagRules.Kinds.Contains(kind)) return Usage("--kind is event, restaurant or film.");
        if (named is { Length: 0 }) return Usage("--item needs the event's ID, the restaurant's link or the film's number.");
        if (verb == "list") return List(production, json, kind, named, output, error, environment);

        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return Usage("Use --dry-run or --confirm, not both.");
        // The same rules as the Admin API (L2-391 criterion 1), checked before a database opens.
        var tags = new List<string>();
        foreach (var part in given["--tag"].Split(','))
        {
            var tag = TagRules.Clean(part);
            if (TagRules.Problem(tag) is { } problem) return Usage(problem);
            if (!tags.Any(one => TagRules.Key(one) == TagRules.Key(tag))) tags.Add(tag);
        }
        var report = new TransferReport("tags " + verb, production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the change first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                // The role is checked before anything is read in detail or changed.
                if (!preview && !CollectionEditStore.May(target.Connection, production, Procedure))
                {
                    error.WriteLine("Your sign-in cannot change tags. Ask an owner to add you to oggio_tag_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                if (Find(target, kind!, named!) is not { } item)
                {
                    error.WriteLine(Missing(kind!));
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var carried = all.Where(tag => tag.Kind == kind && tag.Item == item.Id).OrderBy(tag => tag.Ticks)
                    .ThenBy(tag => tag.Key, StringComparer.Ordinal).ToList();
                var add = verb == "add";
                // A tag some item already carries keeps the spelling first stored.
                string Label(string tag) => all.Where(one => one.Key == TagRules.Key(tag)).OrderBy(one => one.Ticks).FirstOrDefault()?.Label ?? tag;
                var changed = add
                    ? [.. tags.Where(tag => carried.All(one => one.Key != TagRules.Key(tag))).Select(Label)]
                    : carried.Where(one => tags.Any(tag => TagRules.Key(tag) == one.Key)).Select(one => one.Label).ToArray();
                var after = add ? [.. carried.Select(one => one.Label), .. changed]
                    : carried.Select(one => one.Label).Where(label => !changed.Contains(label)).ToArray();
                object Counts(string[] done) => add
                    ? new { kind, item = item.Id, added = done, tags = after }
                    : new { kind, item = item.Id, removed = done, tags = after };
                if (changed.Length == 0)
                    return report.Finish("unchanged", ExitCodes.Success, Counts([]),
                        $"{item.Name} {(add ? "already carries" : "does not carry")} {string.Join(", ", tags)}.");
                var count = changed.Length == 1 ? "1 tag" : changed.Length.ToString(CultureInfo.InvariantCulture) + " tags";
                var where = (add ? " to " : " from ") + item.Name;
                if (preview)
                    return report.Finish("dry-run", ExitCodes.Success, Counts(changed),
                        $"Would {verb} {count}{where}: {string.Join(", ", changed)}.");
                Apply(target, kind!, item.Id, add ? changed : [], add ? [] : changed, environment.Clock.GetUtcNow().UtcTicks);
                return report.Finish("completed", ExitCodes.Success, Counts(changed), $"{(add ? "Added" : "Removed")} {count}{where}.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not change the tags. Check them with og tags list."); }
            // A stack trace could quote stored values.
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    /// <summary>L2-401: renames, merges or deletes a tag on every item, as Manage tags does in Admin.</summary>
    private static int Everywhere(string verb, bool production, bool json, Dictionary<string, string> given, TextWriter output,
        TextWriter error, CliEnvironment environment, Func<string, int> usage)
    {
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return usage("Use --dry-run or --confirm, not both.");
        var rename = verb == "rename";
        var from = TagRules.Clean(given[rename ? "--from" : "--tag"]);
        var to = rename ? TagRules.Clean(given["--to"]) : "";
        // The same rules as the Admin API (L2-391 criterion 1), checked before a database opens.
        if (rename && TagRules.Problem(to) is { } problem) return usage(problem);
        var report = new TransferReport("tags " + verb, production ? "production" : "local", json, output, error, environment);
        if (production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production change needs --confirm. Use --dry-run to see the change first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try { target = TargetResolver.Open(production, !preview, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                if (!preview && !CollectionEditStore.May(target.Connection, production, rename ? RenameProcedure : DeleteProcedure))
                {
                    error.WriteLine("Your sign-in cannot change tags. Ask an owner to add you to oggio_tag_writer.");
                    return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
                }
                var all = Read(target);
                var (fromKey, toKey) = (TagRules.Key(from), TagRules.Key(to));
                var carried = all.Where(tag => tag.Key == fromKey).OrderBy(tag => tag.Ticks).ToList();
                if (carried.Count == 0)
                {
                    error.WriteLine(TagRules.NobodyUses(from));
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was changed.");
                }
                var label = carried[0].Label;
                var items = Count(carried.Count, "item");
                // A name in use keeps the spelling first stored, and renaming to it merges the two.
                var existing = rename && toKey != fromKey ? all.Where(tag => tag.Key == toKey).OrderBy(tag => tag.Ticks).FirstOrDefault() : null;
                var into = existing?.Label ?? to;
                var counts = rename ? (object)new { from = label, to = into, merged = existing != null, items = carried.Count } : new { tag = label, items = carried.Count };
                var said = !rename ? $"“{label}” from {items}" : existing != null ? $"“{label}” into “{into}” on {items}" : $"“{label}” to “{into}” on {items}";
                if (preview)
                    return report.Finish("dry-run", ExitCodes.Success, counts, $"Would {(existing != null ? "merge" : verb)} {said}.");
                using (var transaction = target.Connection.BeginTransaction())
                {
                    if (rename) Rename(target, transaction, fromKey, toKey, into);
                    else Delete(target, transaction, fromKey);
                    transaction.Commit();
                }
                return report.Finish("completed", ExitCodes.Success, counts,
                    $"{(!rename ? "Deleted" : existing != null ? "Merged" : "Renamed")} {said}.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not change the tags. Check them with og tags list."); }
            // A stack trace could quote stored values.
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
        }
    }

    /// <summary>
    /// Moves every row of <paramref name="fromKey"/> to <paramref name="toKey"/>, once per item, in the spelling
    /// <paramref name="label"/>. The style moves with it unless the new key is in use, whose style is kept.
    /// </summary>
    private static void Rename(Target target, DbTransaction transaction, string fromKey, string toKey, string label)
    {
        if (target.Production)
        {
            Run(target, transaction, RenameProcedure, ("@From", fromKey), ("@To", toKey), ("@Label", label), ("@By", Actor));
            return;
        }
        var inUse = Scalar(target, transaction, "SELECT COUNT(*) FROM ItemTags WHERE Key = @To", ("@To", toKey)) > 0 && fromKey != toKey;
        Execute(target, transaction, "DELETE FROM ItemTags WHERE Key = @From AND @From <> @To AND EXISTS (SELECT 1 FROM ItemTags t " +
            "WHERE t.Kind = ItemTags.Kind AND t.ItemId = ItemTags.ItemId AND t.Key = @To)", ("@From", fromKey), ("@To", toKey));
        Execute(target, transaction, "UPDATE ItemTags SET Key = @To, Label = @Label WHERE Key = @From", ("@From", fromKey), ("@To", toKey), ("@Label", label));
        if (fromKey != toKey)
        {
            if (!inUse)
                Execute(target, transaction, "UPDATE TagStyles SET Key = @To, UpdatedBy = @By WHERE Key = @From " +
                    "AND NOT EXISTS (SELECT 1 FROM TagStyles WHERE Key = @To)", ("@From", fromKey), ("@To", toKey), ("@By", Actor));
            Execute(target, transaction, "DELETE FROM TagStyles WHERE Key = @From", ("@From", fromKey));
        }
        Touch(target, transaction, new JsonObject { ["renamed"] = fromKey, ["to"] = toKey, ["actor"] = Actor });
    }

    /// <summary>Takes a tag off every item and forgets its style.</summary>
    private static void Delete(Target target, DbTransaction transaction, string key)
    {
        if (target.Production)
        {
            Run(target, transaction, DeleteProcedure, ("@Key", key), ("@By", Actor));
            return;
        }
        Execute(target, transaction, "DELETE FROM ItemTags WHERE Key = @Key", ("@Key", key));
        Execute(target, transaction, "DELETE FROM TagStyles WHERE Key = @Key", ("@Key", key));
        Touch(target, transaction, new JsonObject { ["deleted"] = key, ["actor"] = Actor });
    }

    private static void Run(Target target, DbTransaction transaction, string procedure, params (string Name, object Value)[] values)
    {
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = System.Data.CommandType.StoredProcedure;
        command.CommandText = procedure;
        foreach (var (name, value) in values) Add(command, name, value);
        command.ExecuteNonQuery();
    }

    private static void Execute(Target target, DbTransaction transaction, string sql, params (string Name, object Value)[] values)
    {
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in values) Add(command, name, value);
        command.ExecuteNonQuery();
    }

    private static long Scalar(Target target, DbTransaction transaction, string sql, params (string Name, object Value)[] values)
    {
        using var command = target.Connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in values) Add(command, name, value);
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Changes the revision row, which is how every replica of the API learns that tags changed.</summary>
    private static void Touch(Target target, DbTransaction transaction, JsonObject what) =>
        Execute(target, transaction, "INSERT INTO AdminDocuments (Id, Data, Version) VALUES (@Id, @Data, @Version) " +
            "ON CONFLICT(Id) DO UPDATE SET Data = excluded.Data, Version = excluded.Version",
            ("@Id", Revision), ("@Data", what.ToJsonString()),
            // SQLite holds a Guid as upper-case text, which is how the API reads it back.
            ("@Version", Guid.NewGuid().ToString().ToUpperInvariant()));

    private static int List(bool production, bool json, string? kind, string? named, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        var report = new TransferReport("tags list", production ? "production" : "local", json, output, error, environment);
        Target target;
        try { target = TargetResolver.Open(production, false, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was read.");
        }
        using (target.Connection)
        {
            try
            {
                var all = Read(target);
                if (kind != null)
                {
                    if (Find(target, kind, named!) is not { } item)
                    {
                        error.WriteLine(Missing(kind));
                        return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was read.");
                    }
                    var carried = all.Where(tag => tag.Kind == kind && tag.Item == item.Id).OrderBy(tag => tag.Ticks)
                        .ThenBy(tag => tag.Key, StringComparer.Ordinal).Select(tag => tag.Label).ToArray();
                    if (!json) foreach (var tag in carried) output.WriteLine(tag);
                    return report.Finish("completed", ExitCodes.Success, new { kind, item = item.Id, tags = carried },
                        carried.Length == 0 ? $"{item.Name} carries no tags." : $"{item.Name} carries {Count(carried.Length, "tag")}.");
                }
                // Most used first and then by name, as the Admin API lists them.
                var inUse = all.GroupBy(tag => tag.Key).Select(group => new
                    {
                        tag = group.OrderBy(tag => tag.Ticks).First().Label,
                        events = group.Count(tag => tag.Kind == TagRules.Event),
                        restaurants = group.Count(tag => tag.Kind == TagRules.Restaurant),
                        films = group.Count(tag => tag.Kind == TagRules.Film)
                    })
                    .OrderByDescending(tag => tag.events + tag.restaurants + tag.films).ThenBy(tag => tag.tag, StringComparer.OrdinalIgnoreCase).ToArray();
                if (!json) foreach (var tag in inUse)
                    output.WriteLine(string.Join("  ", tag.tag, Count(tag.events, "event"), Count(tag.restaurants, "restaurant"), Count(tag.films, "film")));
                return report.Finish("completed", ExitCodes.Success, new { tags = inUse },
                    inUse.Length == 0 ? "No tags." : Count(inUse.Length, "tag") + ".");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not read the tags. Check that your role is oggio_tag_reader."); }
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was read.");
        }
    }

    private static string Count(int n, string one) => n.ToString(CultureInfo.InvariantCulture) + " " + one + (n == 1 ? "" : "s");

    private static string Missing(string kind) => kind switch
    {
        TagRules.Restaurant => "No restaurant has that link or ID. Copy it from Oggio Admin › Restaurants.",
        TagRules.Film => "No film has that number. Copy it from the film's address in Oggio Admin › Film feed.",
        _ => "No event has that ID. Copy it from the event's address in Oggio Admin."
    };

    /// <summary>Every stored tag.</summary>
    internal static List<Tag> Read(Target target)
    {
        using var command = target.Connection.CreateCommand();
        command.CommandText = target.Production
            ? "SELECT Kind, ItemId, [Key], Label, AddedTicks FROM dbo.ItemTags"
            : "SELECT Kind, ItemId, Key, Label, AddedTicks FROM ItemTags";
        var tags = new List<Tag>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            tags.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                Convert.ToInt64(reader.GetValue(4), CultureInfo.InvariantCulture)));
        return tags;
    }

    /// <summary>The item as tags are stored under it, with a name to say back, or null when there is none.</summary>
    private static Item? Find(Target target, string kind, string named)
    {
        var prefix = target.Production ? "dbo." : "";
        if (kind == TagRules.Restaurant)
        {
            using var command = target.Connection.CreateCommand();
            command.CommandText = $"SELECT r.Id, r.Name, r.Slug FROM {prefix}Restaurants r";
            var rows = new List<(Guid Id, string Name, string Slug)>();
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                    rows.Add((reader.GetValue(0) is Guid guid ? guid : Guid.Parse(reader.GetValue(0).ToString()!), reader.GetString(1), reader.GetString(2)));
            var found = rows.Where(row => row.Slug == named || Guid.TryParse(named, out var id) && row.Id == id).ToArray();
            if (found.Length == 0)
            {
                // A link the restaurant had before it was renamed still names it.
                using var old = target.Connection.CreateCommand();
                old.CommandText = $"SELECT RestaurantId FROM {prefix}RestaurantSlugs WHERE Slug = @Slug";
                Add(old, "@Slug", named);
                if (old.ExecuteScalar() is { } owner and not DBNull)
                {
                    var id = owner is Guid guid ? guid : Guid.Parse(owner.ToString()!);
                    found = [.. rows.Where(row => row.Id == id)];
                }
            }
            return found.Length == 1 ? new(found[0].Id.ToString("D"), found[0].Name) : null;
        }
        if (kind == TagRules.Film)
        {
            if (!int.TryParse(named, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return null;
            using var command = target.Connection.CreateCommand();
            command.CommandText = target.Production ? "SELECT Data FROM dbo.TaggableFilms" : $"SELECT Data FROM AdminDocuments WHERE Id = '{FeedStore.FilmKey}'";
            if (command.ExecuteScalar() is not string data) return null;
            var film = JsonSerializer.Deserialize<FilmCatalogue>(data)?.Releases.FirstOrDefault(one => one.Id == number);
            return film == null ? null : new(number.ToString(CultureInfo.InvariantCulture), film.Title);
        }
        // An event is any stored listing, whatever its source or day, as in the Admin catalogue.
        using var transaction = TransferReader.Snapshot(target.Connection, target.Production);
        // The search ends, and its reader closes, before the transaction does: SQL Server refuses to commit past an open reader.
        var listed = TransferReader.Rows(target.Connection, transaction, target.Production)
            .SelectMany(row => EffectiveFeed.Blocks(row) ?? []).SelectMany(block => block.Listings)
            .FirstOrDefault(listing => Verification.EventId(listing) == named);
        transaction.Commit();
        return listed == null ? null : new(named, listed.Title);
    }

    /// <summary>The tags of one item in the order they were added.</summary>
    internal static string[] Of(List<Tag> all, string kind, string item) =>
        [.. all.Where(tag => tag.Kind == kind && tag.Item == item).OrderBy(tag => tag.Ticks).ThenBy(tag => tag.Key, StringComparer.Ordinal).Select(tag => tag.Label)];

    /// <summary>
    /// What to add and remove so that the item carries exactly <paramref name="wanted"/>. A tag some item already
    /// carries keeps the spelling first stored.
    /// </summary>
    internal static (string[] Add, string[] Remove) Plan(List<Tag> all, string kind, string item, IReadOnlyList<string> wanted)
    {
        var carried = all.Where(tag => tag.Kind == kind && tag.Item == item).ToArray();
        var keys = wanted.Select(TagRules.Key).ToHashSet(StringComparer.Ordinal);
        return ([.. wanted.Where(tag => carried.All(one => one.Key != TagRules.Key(tag)))
                .Select(tag => all.Where(one => one.Key == TagRules.Key(tag)).OrderBy(one => one.Ticks).FirstOrDefault()?.Label ?? tag)],
            [.. carried.Where(one => !keys.Contains(one.Key)).Select(one => one.Label)]);
    }

    private static void Apply(Target target, string kind, string item, string[] add, string[] remove, long ticks)
    {
        using var transaction = target.Connection.BeginTransaction();
        Set(target, transaction, kind, item, add, remove, ticks);
        transaction.Commit();
    }

    /// <summary>Adds and removes tags on one item inside the caller's transaction, and changes the revision.</summary>
    internal static void Set(Target target, DbTransaction transaction, string kind, string item, string[] add, string[] remove, long ticks)
    {
        if (target.Production)
        {
            using var command = target.Connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = Procedure;
            Add(command, "@Kind", kind);
            Add(command, "@ItemId", item);
            Add(command, "@Add", new JsonArray([.. add.Select(tag => (JsonNode?)new JsonObject { ["key"] = TagRules.Key(tag), ["label"] = tag })]).ToJsonString());
            Add(command, "@Remove", new JsonArray([.. remove.Select(tag => (JsonNode?)TagRules.Key(tag))]).ToJsonString());
            Add(command, "@AddedBy", Actor);
            Add(command, "@AddedTicks", ticks);
            command.ExecuteNonQuery();
            return;
        }
        for (var i = 0; i < add.Length; i++)
        {
            using var insert = target.Connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO ItemTags (Kind, ItemId, Key, Label, AddedBy, AddedTicks) VALUES (@Kind, @ItemId, @Key, @Label, @AddedBy, @AddedTicks)";
            Add(insert, "@Kind", kind);
            Add(insert, "@ItemId", item);
            Add(insert, "@Key", TagRules.Key(add[i]));
            Add(insert, "@Label", add[i]);
            Add(insert, "@AddedBy", Actor);
            // Tags added together keep the order they were given in.
            Add(insert, "@AddedTicks", ticks + i);
            insert.ExecuteNonQuery();
        }
        foreach (var tag in remove)
        {
            using var delete = target.Connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM ItemTags WHERE Kind = @Kind AND ItemId = @ItemId AND Key = @Key";
            Add(delete, "@Kind", kind);
            Add(delete, "@ItemId", item);
            Add(delete, "@Key", TagRules.Key(tag));
            delete.ExecuteNonQuery();
        }
        using var touch = target.Connection.CreateCommand();
        touch.Transaction = transaction;
        touch.CommandText = "INSERT INTO AdminDocuments (Id, Data, Version) VALUES (@Id, @Data, @Version) " +
            "ON CONFLICT(Id) DO UPDATE SET Data = excluded.Data, Version = excluded.Version";
        Add(touch, "@Id", Revision);
        Add(touch, "@Data", new JsonObject { ["kind"] = kind, ["itemId"] = item, ["actor"] = Actor, ["at"] = ticks }.ToJsonString());
        // SQLite holds a Guid as upper-case text, which is how the API reads it back.
        Add(touch, "@Version", Guid.NewGuid().ToString().ToUpperInvariant());
        touch.ExecuteNonQuery();
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
