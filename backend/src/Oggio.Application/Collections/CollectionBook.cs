using System.Text.Json.Serialization;

namespace Oggio.Application.Collections;

/// <summary>The hero's photo, its words and the edge every crop keeps in view (L2-327).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HeroImage(string PhotoId, string Alt, string Focus);

/// <summary>How a collection's events are chosen (L2-328): <c>picked</c>, by ID and in order, or by a <c>rule</c>.</summary>
public sealed record EventChoice(string Mode, string[] EventIds)
{
    /// <summary>The rule, or the one last used while the events are hand-picked.</summary>
    public string Rule { get; init; } = "";
}

/// <summary>One block of the page under the hero. Each kind uses its own members (L2-329).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionSection(string Kind)
{
    public string Title { get; init; } = "";
    /// <summary>A carousel's events: <c>self</c>, another collection's ID, or <c>query</c>.</summary>
    public string Source { get; init; } = "self";
    /// <summary>The events of a carousel whose source is <c>query</c>, in the language of a rule.</summary>
    public string Query { get; init; } = "";
    public int Limit { get; init; } = 12;
    public string Heading { get; init; } = "";
    public string Text { get; init; } = "";
    public string EventId { get; init; } = "";
    public string Why { get; init; } = "";
}

/// <summary>Everything the team writes about a collection. A draft and the live version have the same shape.</summary>
public sealed record CollectionDraft(string Name, string Tagline, string Intro, string Slug, HeroImage? Hero,
    EventChoice Events, CollectionSection[] Sections)
{
    public CollectionEmails Emails { get; init; } = new(true, CollectionEmails.Added);
    /// <summary>The restaurants shown beside the events, by ID in order (L2-383). They stay until removed.</summary>
    public string[] RestaurantIds { get; init; } = [];
}

/// <summary>One line of a collection's history, such as "created it": what changed, who changed it and when (L2-341).</summary>
public sealed record CollectionChange(string Summary, string Actor, DateTimeOffset At);

public sealed record StoredCollection(Guid Id, CollectionDraft Draft)
{
    /// <summary>What families see, set by the last publish. None while it is a draft.</summary>
    public CollectionDraft? Live { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    /// <summary>When a scheduled draft goes live.</summary>
    public DateTimeOffset? GoesLiveAt { get; init; }
    /// <summary>Goes up by one with each change. A save must carry the one it was made from.</summary>
    public int Version { get; init; } = 1;
    /// <summary>The draft's address while no publish has used it. It is held for this collection and leads nowhere.</summary>
    public string? UnpublishedSlug { get; init; }
    /// <summary>Every change, oldest first. Nothing is ever removed.</summary>
    public List<CollectionChange> History { get; init; } = [];
}

/// <summary>A hero og generated: the model, the prompt and when (L2-357).</summary>
public sealed record GeneratedHero(string Model, string Prompt, DateTimeOffset At);

/// <summary>The "collections" admin document.</summary>
public sealed class CollectionBook
{
    public List<StoredCollection> Collections { get; init; } = [];
    /// <summary>Every slug in use or ever published. One whose collection was deleted has no owner.</summary>
    public Dictionary<string, Guid?> Slugs { get; init; } = [];
    /// <summary>The heroes uploaded here and when. One that no collection uses is removed after a day.</summary>
    public Dictionary<string, DateTimeOffset> Uploads { get; init; } = [];
    /// <summary>Where each hero og generated came from, by photo ID (L2-357).</summary>
    public Dictionary<string, GeneratedHero> Generated { get; init; } = [];

    /// <summary>Whether a photo is the hero of any collection, as families see it or in its draft.</summary>
    public bool Uses(string photoId) =>
        Collections.Any(item => item.Draft.Hero?.PhotoId == photoId || item.Live?.Hero?.PhotoId == photoId);
}

public interface ICollectionStore
{
    /// <summary>Changes with every save. Null before the first.</summary>
    Task<Guid?> Revision(CancellationToken token);
    Task<CollectionBook> Read(CancellationToken token);
    Task<byte[]?> Photo(Guid id, CancellationToken token);
}
