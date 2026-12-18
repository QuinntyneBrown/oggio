using System.Globalization;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Application.Collections;

/// <summary>A detail that breaks a rule, with the field to show it under.</summary>
public sealed class CollectionFieldException(string name, string message) : Exception(message)
{
    public string Field => name;
}

/// <summary>The words of a draft and its hero (L2-326, L2-327).</summary>
public sealed record CollectionWords(string Name, string Tagline, string Intro, string Slug, HeroImage? Hero);

/// <summary>What was typed for one collection, before any of it is checked (L2-326 to L2-329).</summary>
public sealed record CollectionEdit(string? Name, string? Tagline, string? Intro, string? Slug, HeroImage? Hero,
    string Mode, string? Rule, string[]? EventIds, CollectionSection?[]? Sections, string[]? RestaurantIds = null);

/// <summary>
/// The rules of the collection editor (L2-326 to L2-330). Oggio Admin and og both save through them, so a change the
/// editor refuses is refused from the command line with the same words (L2-359).
/// </summary>
public static class CollectionEditor
{
    public const int LongestName = 60;
    public const int LongestTagline = 100;
    public const int LongestIntro = 600;
    public const int LongestAlt = 140;
    public const int MostRestaurants = 50;
    private static readonly TimeSpan Soonest = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Latest = TimeSpan.FromDays(365);
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    public static CollectionWords Words(CollectionDraft draft) => new(draft.Name, draft.Tagline, draft.Intro, draft.Slug, draft.Hero);

    /// <summary>The typed words and hero, trimmed and within the editor's limits.</summary>
    /// <exception cref="CollectionFieldException">One of them breaks a rule.</exception>
    public static CollectionWords Checked(CollectionEdit typed)
    {
        if (typed.EventIds == null || typed.Mode is not ("picked" or "rule")) throw new CollectionFieldException("events", "Say which events belong.");
        var name = typed.Name?.Trim() ?? "";
        var tagline = typed.Tagline?.Trim() ?? "";
        var intro = (typed.Intro ?? "").ReplaceLineEndings("\n").Trim();
        var slug = typed.Slug ?? "";
        if (name.Length == 0) throw new CollectionFieldException("name", "Enter a name.");
        foreach (var (field, value, longest) in new[] { ("name", name, LongestName), ("tagline", tagline, LongestTagline), ("intro", intro, LongestIntro) })
            if (value.Length > longest) throw new CollectionFieldException(field, $"Use up to {longest} characters.");
        if (CollectionSlugs.Problem(slug) is { } problem) throw new CollectionFieldException("slug", problem);
        var hero = typed.Hero is { } image ? image with { Alt = image.Alt?.Trim() ?? "" } : null;
        if (hero?.Alt.Length > LongestAlt) throw new CollectionFieldException("alt", $"Use up to {LongestAlt} characters.");
        if (hero != null && hero.Focus is not ("top" or "middle" or "bottom"))
            throw new CollectionFieldException("focus", "Keep the top, middle or bottom in view.");
        return new(name, tagline, intro, slug, hero);
    }

    /// <summary>The typed rule. While the events are hand-picked the rule is only kept for later, so it may be unfinished.</summary>
    /// <exception cref="CollectionFieldException">The rule cannot be read.</exception>
    public static string Rule(string mode, string? typed)
    {
        var rule = typed?.Trim() ?? "";
        try
        {
            if (mode == "rule" ? rule.Length > 0 : rule.Length > CollectionRule.Longest) CollectionRule.Parse(rule);
        }
        catch (RuleProblemException problem) { throw new CollectionFieldException("rule", problem.Message); }
        return rule;
    }

    /// <summary>A time on Toronto's clock, such as 2026-06-15T07:00, as the instant a collection goes live (L2-330 criterion 3).</summary>
    /// <exception cref="CollectionFieldException">It is under 5 minutes or over a year from <paramref name="now"/>.</exception>
    public static DateTimeOffset Time(DateTime local, DateTimeOffset now)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // The hour that the clocks skip in March is read an hour later.
        if (Toronto.IsInvalidTime(local)) local = local.AddHours(1);
        var time = new DateTimeOffset(local, Toronto.GetUtcOffset(local)).ToUniversalTime();
        var ahead = time - now;
        if (ahead < Soonest) throw new CollectionFieldException("goesLiveAt", "Choose a time at least 5 minutes from now.");
        if (ahead > Latest) throw new CollectionFieldException("goesLiveAt", "Choose a time within a year.");
        return time;
    }

    /// <summary>An instant as the history words it: Toronto's clock, such as "Mon 15 Jun, 07:00".</summary>
    public static string When(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, Toronto).ToString("ddd d MMM, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Every other collection that is published or scheduled. A carousel can show one of these (L2-329 criterion 4).</summary>
    public static IEnumerable<StoredCollection> Others(StoredCollection item, CollectionBook book) =>
        book.Collections.Where(other => other.Id != item.Id && (other.Live != null || other.GoesLiveAt != null));

    /// <summary>The published events of another collection, or those a scheduled one will open with.</summary>
    public static EventChoice Shown(StoredCollection other) => (other.Live ?? other.Draft).Events;

    /// <summary>
    /// Whether two versions say the same. A record compares its arrays by reference, so the two are compared as they are
    /// stored. Words an email has used are gone from both.
    /// </summary>
    public static bool Same(CollectionDraft one, CollectionDraft other, IReadOnlySet<long> used)
    {
        string Text(CollectionDraft draft) => JsonSerializer.Serialize(draft with { Emails = draft.Emails.Without(used) });
        return Text(one) == Text(other);
    }

    /// <summary>
    /// One save of the editor (L2-330 criteria 2, 5 and 6): the collection with its checked details as the draft, or null
    /// when nothing would change. <paramref name="publish"/> makes that draft what families see, now or at
    /// <paramref name="time"/>. A new address is recorded in <paramref name="book"/>.
    /// </summary>
    /// <param name="next">The words from <see cref="Checked"/>.</param>
    /// <param name="rule">The rule from <see cref="Rule"/>.</param>
    /// <param name="used">When the headlines that emails have already used were written.</param>
    /// <param name="emails">The email choices to keep, given those the draft has now.</param>
    /// <param name="canUse">Whether a photo may become the hero.</param>
    /// <exception cref="CollectionFieldException">A detail breaks a rule, or the draft is not ready to go live.</exception>
    public static async Task<StoredCollection?> Apply(StoredCollection item, CollectionBook book, CollectionEdit typed, CollectionWords next,
        string rule, bool publish, DateTimeOffset? time, CollectionEvents.Open open, IReadOnlySet<long> used,
        Func<CollectionEmails, CollectionEmails> emails, Func<string, Task<bool>> canUse, string actor, DateTimeOffset now,
        CancellationToken token)
    {
        var before = Words(item.Draft);
        var others = Others(item, book).ToArray();
        var choice = typed.Mode == "rule" ? ByRule(rule, item.Draft.Events) : Picked(typed.EventIds!, rule, item.Draft.Events, open.Shows);
        var sections = CollectionSections.Checked(typed.Sections, item.Draft.Sections,
            [.. others.Select(other => other.Id.ToString())], open.Shows);
        // Leaving the restaurants out of a save keeps them. They are checked against the restaurants that exist before this.
        string[] restaurants = typed.RestaurantIds is { } given ? [.. given.Distinct()] : item.Draft.RestaurantIds;
        if (restaurants.Length > MostRestaurants)
            throw new CollectionFieldException("restaurants", $"A collection can hold {MostRestaurants} restaurants.");
        var sending = item.Draft.Emails.Without(used);
        var kept = emails(sending);
        var draft = new CollectionDraft(next.Name, next.Tagline, next.Intro, next.Slug, next.Hero, choice, sections) { Emails = kept, RestaurantIds = restaurants };
        // The job publishes the latest saved draft, so nothing may go missing while it waits.
        if (publish || item.GoesLiveAt != null)
        {
            var filled = new HashSet<string>();
            foreach (var (source, shown) in others.Select(other => (other.Id.ToString(), Shown(other))).Append(("self", choice)))
                if ((await open.Of(shown, token)).Events.Length > 0) filled.Add(source);
            var queries = new HashSet<string>();
            foreach (var query in sections.Where(section => section.Source == "query").Select(section => section.Query).Distinct())
                if ((await open.Of(query, token)).Events.Length > 0) queries.Add(query);
            PublishCheck.Ensure(draft, open.Shows, section => section.Source == "query" ? queries.Contains(section.Query) : filled.Contains(section.Source));
        }
        var changed = before != next || choice != item.Draft.Events || sections != item.Draft.Sections || kept != sending
            || !restaurants.SequenceEqual(item.Draft.RestaurantIds);
        var waiting = item.Live == null || !Same(item.Live, draft, used);
        var goesLive = publish && time == null && waiting;
        var goesLiveAt = goesLive || !waiting ? null : time ?? item.GoesLiveAt;
        var scheduled = goesLiveAt != null && goesLiveAt != item.GoesLiveAt;
        if (!changed && !goesLive && !scheduled) return null;

        if (next.Hero is { } hero && hero.PhotoId != before.Hero?.PhotoId && !await canUse(hero.PhotoId))
            throw new CollectionFieldException("hero", "That image is no longer here. Choose another.");
        var saved = before.Slug != next.Slug ? Move(item, next.Slug, book.Slugs) : item;
        saved = saved with
        {
            Version = item.Version + 1,
            Draft = draft,
            GoesLiveAt = goesLiveAt,
            History = changed ? [.. item.History, new(Changes(before, next, choice == item.Draft.Events ? null
                : choice.Mode == "rule" && item.Draft.Events.Mode == "rule" ? "rule" : "events", sections != item.Draft.Sections, kept != sending, !restaurants.SequenceEqual(item.Draft.RestaurantIds)),
                actor, now)] : item.History
        };
        if (goesLive) saved = GoLive(saved, actor, now);
        if (scheduled)
            saved = saved with { History = [.. saved.History, new($"scheduled it for {When(goesLiveAt!.Value)}", actor, now)] };
        return saved;
    }

    /// <summary>The collection with its draft as what families see. From its first publish an address is kept for good, so nothing is left to let go.</summary>
    public static StoredCollection GoLive(StoredCollection item, string actor, DateTimeOffset now) => item with
    {
        Live = item.Draft,
        PublishedAt = now,
        GoesLiveAt = null,
        UnpublishedSlug = null,
        History = [.. item.History, new("published it", actor, now)]
    };

    // An event that ended or lost its picture is not in the list an admin saw. Leaving it out changes nothing by itself.
    private static EventChoice Picked(string[] typed, string rule, EventChoice before, Func<string, bool> showing)
    {
        string[] next = [.. typed.Distinct()];
        if (next.Length > CollectionEvents.MostPicked)
            throw new CollectionFieldException("events", $"A collection can hold {CollectionEvents.MostPicked} hand-picked events.");
        if (next.Any(id => !showing(id) && !before.EventIds.Contains(id)))
            throw new CollectionFieldException("events", "One of these events can’t be shown any more. Remove it or choose another.");
        if (before.Mode == "picked" && next.Where(showing).SequenceEqual(before.EventIds.Where(showing))) return before;
        return new("picked", next) { Rule = rule };
    }

    private static EventChoice ByRule(string rule, EventChoice before) =>
        before.Mode == "rule" && before.Rule == rule ? before : new("rule", []) { Rule = rule };

    // An address that was never published is let go. One that was stays with its collection, and can be used again by it.
    private static StoredCollection Move(StoredCollection item, string slug, Dictionary<string, Guid?> slugs)
    {
        var known = slugs.TryGetValue(slug, out var owner);
        if (known && owner != item.Id) throw new CollectionFieldException("slug", "That link is taken. Choose another.");
        if (item.UnpublishedSlug is { } unused) slugs.Remove(unused);
        slugs[slug] = item.Id;
        return item with { UnpublishedSlug = known ? null : slug };
    }

    private static string Changes(CollectionWords before, CollectionWords next, string? events, bool sections, bool emails, bool restaurants)
    {
        var parts = new List<string>();
        if (before.Name != next.Name) parts.Add("name");
        if (before.Tagline != next.Tagline) parts.Add("tagline");
        if (before.Intro != next.Intro) parts.Add("introduction");
        if (before.Slug != next.Slug) parts.Add("link");
        if (before.Hero != next.Hero) parts.Add("hero image");
        if (events != null) parts.Add(events);
        if (sections) parts.Add("sections");
        if (restaurants) parts.Add("restaurants");
        if (emails) parts.Add("email updates");
        return "changed the " + (parts.Count == 1 ? parts[0] : string.Join(", ", parts[..^1]) + " and " + parts[^1]);
    }
}
