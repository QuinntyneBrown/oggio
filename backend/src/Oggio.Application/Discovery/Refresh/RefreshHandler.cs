using Mediator;
using Oggio.Domain;
namespace Oggio.Application.Discovery;

public sealed class RefreshHandler(IFeedStore store, IFetcher fetch, IEnumerable<IEventAdapter> parsers, Catalog catalog, TimeProvider clock) : ICommandHandler<Refresh, string>
{
    public async ValueTask<string> Handle(Refresh request, CancellationToken token)
    {
        var source = request.Source;
        if (!source.Approved) return "Terms not approved";
        var key = source.Url.AbsoluteUri;
        var previous = await store.Find(key, token);
        if (!Verification.Due(previous, clock.GetUtcNow())) return "Not due";
        var download = await fetch.Read(source, previous, token);
        if (download == null) return "Access declined or unavailable";
        var parser = parsers.Single(p => p.Format == source.Format);
        var unchanged = download.Body == null;
        var items = unchanged ? previous!.Listings : parser.Parse(source, download.Body!);
        var now = clock.GetUtcNow();
        var listings = Verification.Check(previous, items, now, catalog);
        await store.Put(new(key, now, unchanged ? previous!.Tag : download.Tag, unchanged ? previous!.Modified : download.Modified, listings), token);
        return $"Checked {listings.Length} listings";
    }
}
