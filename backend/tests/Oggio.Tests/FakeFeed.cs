using Oggio.Application.Discovery;
using Oggio.Domain;
namespace Oggio.Tests;

public class FakeFeed : IFetcher, IFeedStore, IEventAdapter
{
    public string Format => "fake";
    public FeedSnapshot? Latest { get; set; }
    public Download? Response { get; set; } = new("new", "etag");
    public Listing[] Events { get; set; } = [];
    public int Reads { get; private set; }
    public IEnumerable<Listing> Parse(Source source, string content) => Events;
    public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token) { Reads++; return Task.FromResult(Response); }
    public Task<FeedSnapshot?> Find(string url, CancellationToken token) => Task.FromResult(Latest);
    public Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token) =>
        Task.FromResult(urls.Select(_ => Latest?.CheckedAt).ToArray());
    public Task Put(FeedSnapshot snapshot, CancellationToken token) { Latest = snapshot; return Task.CompletedTask; }
}
