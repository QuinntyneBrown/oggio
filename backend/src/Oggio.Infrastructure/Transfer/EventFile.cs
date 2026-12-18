using Oggio.Domain;
namespace Oggio.Infrastructure.Transfer;

/// <summary>A problem at a JSON path. It never carries a value from the file.</summary>
public sealed record Issue(string Path, string Code);

public sealed record ValidationResult(long ReadCount, long ErrorCount, IReadOnlyList<Issue> Issues)
{
    public bool IsValid => ErrorCount == 0;
}

/// <summary>One source check in an event file.</summary>
public sealed record FeedHeader(int Index, string Source, string? Format, DateTimeOffset CheckedAt, DateTimeOffset? GeneratedAt);

/// <summary>
/// Receives listings as they are read. A feed's header may follow its listings, so it arrives when the
/// feed closes. Nothing is usable unless the whole file turns out to be valid.
/// </summary>
public interface ITransferSink
{
    void Listing(int feed, int index, Listing item);
    void Feed(FeedHeader header);
    /// <summary>The tags staff gave one event (L2-397 criterion 6). A file from before tags has none.</summary>
    void Tags(string eventId, string[] tags) { }
}
