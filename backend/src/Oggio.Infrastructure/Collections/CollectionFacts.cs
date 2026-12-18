using System.Data.Common;
using System.Text.Json;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;
using Oggio.Infrastructure.Transfer;

namespace Oggio.Infrastructure.Collections;

/// <summary>
/// What og reads to work out a collection's events with the code Oggio Admin uses (L2-358): the events of approved
/// sources that have not ended, their described pictures and their scores. Locally it reads the tables. In production
/// it reads the transfer views, <c>dbo.ImageCatalogue</c> and <c>dbo.CollectionScores</c> (L2-362).
/// </summary>
public static class CollectionFacts
{
    public static string Probe(bool production) => production
        ? "SELECT TOP 0 Data, Version FROM dbo.ImageCatalogue; SELECT TOP 0 Id, Live FROM dbo.CollectionScores"
        : "SELECT Id, Data FROM EventScores LIMIT 0";

    /// <param name="catalogue">The Admin catalogue, whose described pictures decide what a collection can show.</param>
    public static EventSources Read(DbConnection connection, bool production, Catalogue catalogue, DateTimeOffset now) =>
        new(new Stored(Events(connection, production, now)), new Described(catalogue), new Numbers(Scores(connection, production)),
            Tags(connection, production));

    /// <summary>The pictures of one event that families can see: those with alt text that Oggio hosts, cover first (L2-294).</summary>
    public static EventPhoto[] Photos(Catalogue catalogue, string eventId) =>
        catalogue.Edits.GetValueOrDefault(eventId) is not { } item ? []
            : [.. item.Images.Where(image => image.Alt.Length > 0 && Guid.TryParse(image.Id, out _))
                .OrderByDescending(image => image.Id == item.CoverId).Select(image => new EventPhoto(image.Id, image.Alt) { Illustration = image.Origin == "generated" ? true : null })];

    /// <summary>The described covers of events. Each can be a collection's hero (L2-327 criterion 2).</summary>
    public static HashSet<string> Covers(Catalogue catalogue) =>
        [.. catalogue.Edits.Values.Select(item => item.Cover).OfType<EventImage>().Where(image => Guid.TryParse(image.Id, out _))
            .Select(image => image.Id)];

    // One copy of every event that has not ended, from the sources this environment approves. A local source is
    // published in production only by a granted import. Locally the site reads every approved source.
    private static KnownEvent[] Events(DbConnection connection, bool production, DateTimeOffset now)
    {
        var feeds = new List<FeedSnapshot>();
        using var transaction = TransferReader.Snapshot(connection, production);
        var directory = TransferReader.Directory(connection, transaction, production);
        var allowed = directory.Where(source => source.Active && source.Approved &&
                (!production || source.Published || !source.Format.StartsWith("local-", StringComparison.Ordinal)))
            .SelectMany(source => source.FormerUrl == null ? new[] { source.Id } : [source.Id, FeedStore.Id(source.FormerUrl)])
            .ToHashSet(StringComparer.Ordinal);
        // Once a new address has its own snapshot, the former one is history.
        var superseded = directory.Where(source => source.FormerUrl != null &&
                TransferReader.Row(connection, transaction, production, FeedStore.Id(source.Url)) is { Data: not "null" })
            .Select(source => FeedStore.Id(source.FormerUrl!)).ToHashSet(StringComparer.Ordinal);
        foreach (var row in TransferReader.Rows(connection, transaction, production))
        {
            if (!allowed.Contains(row.Id) || superseded.Contains(row.Id)) continue;
            foreach (var block in EffectiveFeed.Blocks(row) ?? [])
                if (Uri.TryCreate(block.Source, UriKind.Absolute, out _))
                    feeds.Add(new(block.Source, block.CheckedAt, null, null, block.Listings) { GeneratedAt = block.GeneratedAt });
        }
        transaction.Commit();
        return Verification.Upcoming(feeds, now);
    }

    // The number families see for each event: an admin's override, or the engine's.
    private static Dictionary<string, int?> Scores(DbConnection connection, bool production)
    {
        using var command = connection.CreateCommand();
        command.CommandText = production ? "SELECT Id, Live FROM dbo.CollectionScores" : "SELECT Id, Data FROM EventScores";
        command.CommandTimeout = 120;
        using var reader = command.ExecuteReader();
        var scores = new Dictionary<string, int?>(StringComparer.Ordinal);
        while (reader.Read())
        {
            int? live;
            if (production) live = reader.IsDBNull(1) ? null : reader.GetInt32(1);
            else live = JsonSerializer.Deserialize<ScoreState>(reader.GetString(1))?.Live;
            scores[reader.GetString(0)] = live;
        }
        return scores;
    }

    // The tags a rule can read (L2-396). A sign-in from before the tag grants reads none, as og did before tags, so
    // no command that counts a collection stops working until infra/setup.ps1 -PermissionsOnly has run.
    private static Tagged? Tags(DbConnection connection, bool production)
    {
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = production
                ? "SELECT ItemId, Label FROM dbo.ItemTags WHERE Kind = 'event' ORDER BY AddedTicks"
                : "SELECT ItemId, Label FROM ItemTags WHERE Kind = 'event' ORDER BY AddedTicks";
            using var reader = command.ExecuteReader();
            var tags = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            while (reader.Read())
            {
                if (!tags.TryGetValue(reader.GetString(0), out var carried)) tags[reader.GetString(0)] = carried = [];
                carried.Add(reader.GetString(1));
            }
            return new(tags.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal));
        }
        catch (DbException)
        {
            return null;
        }
    }

    private sealed class Tagged(IReadOnlyDictionary<string, string[]> tags) : IEventTags
    {
        private readonly Guid revision = Guid.NewGuid();
        public Task<Guid?> Revision(CancellationToken token) => Task.FromResult<Guid?>(revision);
        public Task<IReadOnlyDictionary<string, string[]>> OfEvents(CancellationToken token) => Task.FromResult(tags);
    }

    private sealed class Stored(KnownEvent[] upcoming) : IListings
    {
        private readonly EventInventory inventory = new([.. upcoming.Select(known => known.Item)], []) { Upcoming = new(upcoming) };
        public Task<Listing[]> Read(CancellationToken token) => Task.FromResult(inventory.Listings);
        public Task<EventInventory> ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private sealed class Described(Catalogue catalogue) : IEventPhotos
    {
        public Task<EventPhoto[]> For(string eventId, CancellationToken token) => Task.FromResult(Photos(catalogue, eventId));

        public Task<IReadOnlyDictionary<string, EventPhoto[]>> For(string[] eventIds, CancellationToken token) =>
            Task.FromResult<IReadOnlyDictionary<string, EventPhoto[]>>(eventIds.Distinct()
                .Select(id => (Id: id, Photos: Photos(catalogue, id))).Where(found => found.Photos.Length > 0)
                .ToDictionary(found => found.Id, found => found.Photos));
    }

    private sealed class Numbers(Dictionary<string, int?> live) : IScores
    {
        public Task<IReadOnlyDictionary<string, PublicScore>> Read(IEnumerable<string> eventIds, CancellationToken token) =>
            Task.FromResult<IReadOnlyDictionary<string, PublicScore>>(eventIds.Distinct().Where(live.ContainsKey)
                .ToDictionary(id => id, id => new PublicScore(live[id])));

        public Task<ScoreBreakdown> Breakdown(string eventId, CancellationToken token) =>
            Task.FromResult(new ScoreBreakdown(live.GetValueOrDefault(eventId), 0, null, null, []));
    }
}
