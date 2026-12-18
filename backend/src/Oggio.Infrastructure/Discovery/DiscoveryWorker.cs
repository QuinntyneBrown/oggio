using System.Collections.Concurrent;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public record DiscoveryEntry(string Id, Source Source, SourceRevision? Revision)
{
    public static async Task<DiscoveryEntry[]> Load(FamilyDb db, Source[] sources, bool includeManaged, CancellationToken token)
    {
        var entries = sources.Select(s => new DiscoveryEntry(RefreshEstimate.Id(s), s, null)).ToList();
        if (includeManaged)
            foreach (var revision in await ManagedSources.Read(db, token))
                if (revision.Mapping.Valid && !entries.Any(e => e.Source.Url == new Uri(revision.Mapping.Url) ||
                    e.Source.Formerly == new Uri(revision.Mapping.Url)))
                    entries.Add(new(revision.Id, revision.Mapping.ToSource() with
                    { Approved = revision.Approved && revision.Enabled && revision.Mapping.Ready }, revision));
        return entries.ToArray();
    }
}

// Both the scheduled container and a manually launched execution enter here.
// The browser supplies neither the job template nor publisher configuration.
public sealed class DiscoveryWorker(IServiceScopeFactory scopes, TimeProvider clock, IFetcher fetcher)
{
    // L2-318: after the events are stored, embed those whose text changed. A host without Azure OpenAI skips this,
    // and a failure never fails discovery: its events are tried again on the next run.
    private static async Task<Oggio.Application.Recommendations.EmbedReport?> Embed(IServiceProvider services, CancellationToken token)
    {
        if (services.GetService<Oggio.Application.Recommendations.EventEmbedder>() is not { } embedder) return null;
        try
        {
            var report = await embedder.Run(token);
            Console.WriteLine("Embeddings {0}", JsonSerializer.Serialize(report));
            return report;
        }
        catch (Exception error) when (!token.IsCancellationRequested)
        {
            Console.Error.WriteLine("Could not embed events: {0}", error.GetType().Name);
            return null;
        }
    }

    public async Task<JobRun?> Execute(Source[] sources, bool includeManaged, string? request,
        string trigger, CancellationToken token)
    {
        await using var lifetime = scopes.CreateAsyncScope();
        var services = lifetime.ServiceProvider;
        var history = services.GetRequiredService<JobHistory>();
        var db = services.GetRequiredService<FamilyDb>();
        var entries = await DiscoveryEntry.Load(db, sources, includeManaged, token);
        if (request == null) entries = entries.Where(e => e.Revision == null || e.Source.Approved).ToArray();
        var execution = Environment.GetEnvironmentVariable("CONTAINER_APP_JOB_EXECUTION_NAME");
        JobRun run;
        if (request != null)
        {
            if (!Guid.TryParseExact(request, "N", out _) || await history.Find(request, token) is not
                { Trigger: "Manual", Status: "Queued", Job: "Discovery" } pending) return null;
            run = pending;
            var chosen = entries.Where(e => run.Selected.Contains(e.Id)).ToArray();
            if (chosen.Length == 0 || chosen.Length != run.Selected.Length ||
                chosen.Select(e => e.Id).Distinct().Count() != chosen.Length ||
                chosen.Any(e => e.Revision != null && run.SourceVersions?.GetValueOrDefault(e.Id) != e.Revision.Version) ||
                !await ManagedSources.Owner(db, run.Actor, token))
                return await history.Change(run.Id, r => r with { Status = "Cancelled", EndedAt = clock.GetUtcNow(),
                    Reason = "Access or registry changed" }, token);
            entries = chosen;
        }
        else
        {
            if (trigger == "Scheduled")
            {
                await history.Cleanup(token);
                // L2-304: details of events whose page has expired. A failure here never stops discovery.
                try
                {
                    if (services.GetService<EventDetailStore>() is { } details && services.GetService<IListings>() is { } listings)
                        await details.Erase(listings, token);
                }
                catch (Exception) when (!token.IsCancellationRequested) { }
                // L2-391 criterion 5: an event's tags go when its details do.
                try
                {
                    if (services.GetService<ItemTagStore>() is { } tags && services.GetService<IListings>() is { } listed)
                        await tags.Erase(listed, token);
                }
                catch (Exception) when (!token.IsCancellationRequested) { }
            }
            var queued = await history.Queue(new JobRun(Guid.NewGuid().ToString("N"), "Discovery", trigger,
                includeManaged ? "All" : "Selected", entries.Select(e => e.Id).ToArray(), null, clock.GetUtcNow())
            {
                SourceVersions = entries.Where(e => e.Revision != null).ToDictionary(e => e.Id, e => e.Revision!.Version)
            }, token);
            if (!queued.Created) return null;
            run = queued.Run;
        }
        if (await history.Change(run.Id, r => r.Status != "Queued" ? null : r with { Status = "Running",
            StartedAt = clock.GetUtcNow(), Execution = execution ?? r.Execution ?? "local-" + run.Id,
            Version = Environment.GetEnvironmentVariable("OGGIO_COMMIT") ?? "local" }, token) == null) return null;

        var directories = new LocationDirectories();
        var traffic = fetcher as PoliteFetcher;
        var byUrl = entries.ToDictionary(e => e.Source.Url.AbsoluteUri);
        var ids = new ConcurrentDictionary<string, string[]>();
        using var progress = new SemaphoreSlim(1);
        try
        {
            var completed = await RefreshPass.Run(entries.Select(e => e.Source), clock, async (source, cancellation) =>
            {
                var entry = byUrl[source.Url.AbsoluteUri];
                await using var scope = scopes.CreateAsyncScope();
                var provider = scope.ServiceProvider;
                var store = provider.GetRequiredService<IFeedStore>();
                var start = clock.GetUtcNow();
                var before = await store.Find(source.Url.AbsoluteUri, cancellation);
                var initial = traffic?.Count(source.Url.IdnHost) ?? default;
                var refresh = new Refresh(source) { Directories = directories };
                string outcome;
                FeedSnapshot? after = before;
                try
                {
                    outcome = entry.Revision is { Approved: true, Enabled: false } ? "Disabled" :
                        await provider.GetRequiredService<IMediator>().Send(refresh, cancellation);
                    if (outcome == Refresh.Unavailable && traffic?.Blocked(source.Url.IdnHost) == true)
                        outcome = "Blocked by publisher policy";
                    if (outcome.StartsWith("Checked", StringComparison.Ordinal))
                        after = await store.Find(source.Url.AbsoluteUri, cancellation);
                }
                catch (Exception error) when (!cancellation.IsCancellationRequested)
                {
                    outcome = error.GetType().Name;
                }
                var final = traffic?.Count(source.Url.IdnHost) ?? default;
                var result = SourceResult.Compare(entry.Id, source, start, clock.GetUtcNow(), outcome, before, after,
                    final.Requests - initial.Requests, final.Bytes - initial.Bytes, refresh.Rejected, refresh.Duplicates);
                if (result.Status == "Failed")
                {
                    await using var audit = scopes.CreateAsyncScope();
                    await audit.ServiceProvider.GetRequiredService<SourceMonitor>().Failure(source,
                        outcome == Refresh.Unavailable ? "unavailable" : outcome, cancellation);
                }
                if (result.Checked != null && after != null)
                    ids[entry.Id] = after.Listings.Select(Verification.EventId).Distinct().ToArray();
                Console.WriteLine("{0} {1} {2} {3}", source.Region, source.Format, source.Url.Host, outcome);
                await progress.WaitAsync(cancellation);
                try
                {
                    await history.Change(run.Id, r => r with { Results = [..r.Results, result] }, cancellation);
                }
                finally { progress.Release(); }
            }, token);

            var now = clock.GetUtcNow();
            services.GetRequiredService<PublicEventIndex>().Invalidate();
            var inventory = await services.GetRequiredService<IListings>().Read(token);
            db.Add(new AdminDocument { Id = "events-" + run.Id, Data = JsonSerializer.Serialize(ids) });
            var embeddings = await Embed(services, token);
            return await history.Change(run.Id, r => r with
            {
                Status = completed ? r.Outcome : "Timed out", EndedAt = now,
                Upcoming = inventory.Count(l => l.Start >= now),
                UniqueChecked = ids.Values.SelectMany(x => x).Distinct().Count(),
                Embeddings = embeddings
            }, token);
        }
        catch (Exception error)
        {
            await history.Change(run.Id, r => r with { Status = token.IsCancellationRequested ? "Cancelled" : "Failed",
                EndedAt = clock.GetUtcNow(), Reason = error.GetType().Name }, CancellationToken.None);
            throw;
        }
    }
}
