using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Oggio.Application.Collections;
using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Email;

/// <summary>An event as an update lists it. <c>Page</c> is the end of its address, and <c>Photo</c> a path on Oggio's site.</summary>
public sealed record MailedEvent(string Title, string Venue, DateTimeOffset Start, decimal? Price, string Page, string Photo);

/// <summary>
/// What one update says. <c>Headline</c> and <c>Intro</c> are the team's, or empty. <c>Hero</c> is a path on Oggio's site,
/// or null while the picture is not public. <c>Count</c> is every event of the collection, and <c>Events</c> the first
/// of the <c>New</c> ones.
/// </summary>
public sealed record CollectionMailing(string Name, string Tagline, string Slug, string Headline, string Intro, string Every,
    string? Hero, string HeroAlt, int Count, int New, MailedEvent[] Events);

/// <summary>
/// L2-336: what is new in a collection, in HTML and plain text with the same content. It stays light in every mail app, as
/// the share email does. Everything the team or a listing wrote is encoded as text.
/// </summary>
public static partial class CollectionUpdateEmail
{
    public const int MostEvents = 6;
    private const string Invitation = "Want one good thing picked for your family every day?";

    [GeneratedRegex(@"\A.*?[.!?](?=\s|\z)", RegexOptions.Singleline)]
    private static partial Regex FirstSentence();

    public static string Subject(CollectionMailing mailing) => $"{mailing.New} new in {mailing.Name}";

    /// <param name="one">The link that stops this collection's emails.</param>
    /// <param name="all">The link that stops every Oggio email.</param>
    public static Mail Build(string to, CollectionMailing mailing, string site, string one, string all, string postal)
    {
        var page = $"{site}/c/{mailing.Slug}";
        var subject = Subject(mailing);
        var headline = mailing.Headline.Length > 0 ? mailing.Headline : subject;
        var intro = (mailing.Intro.Length > 0 ? mailing.Intro : mailing.Tagline).ReplaceLineEndings("\n");
        var see = $"See all {mailing.Count} in {mailing.Name}";
        var why = $"You’re getting this because you signed up for {mailing.Name} updates ({Often(mailing.Every)}).";
        var stop = $"Unsubscribe from {mailing.Name}";

        var text = new StringBuilder($"{mailing.Name}\n{headline}\n\n{intro}\n\nView in browser: {page}\n\n");
        var rows = new StringBuilder(Row("0", Accent(E(mailing.Name), 14) + Title(headline, above: 4) +
            Soft(E(intro).Replace("&#xA;", "<br>"), above: 12)));
        var first = true;
        foreach (var item in mailing.Events.Take(MostEvents))
        {
            var time = item.Start.ToString("ddd d MMM · h:mm tt", CultureInfo.InvariantCulture).ToUpperInvariant();
            var where = $"{item.Venue} · {Price(item.Price)}";
            var link = $"{site}/e/{item.Page}";
            text.Append($"{time}\n{item.Title}\n{where}\nSee the event: {link}\n\n");
            rows.Append(Row(first ? "44px 0 20px" : "20px 0", Photo(site + item.Photo, item.Title) +
                Accent(E(time), 12, above: 12, more: ";letter-spacing:0.025em") + Event(item.Title, size: 20, above: 4) +
                Soft(E(where), 15, above: 4) + More("See the event", link, 1.5, 4, item.Title), line: !first));
            first = false;
        }
        text.Append($"{see}: {page}\n\n{Invitation}\nTry Oggio, free: {site}\n\n{why}\n{stop}: {one}\nStop all Oggio emails: {all}\nOggio · {postal}\n");
        rows.Append(Row("8px 0 32px", Button(see, page, round: 36)))
            .Append(Row("24px 0 0", Ink(E(Invitation), 15) + More("Try Oggio, free", site, 1.65, 0), line: true));
        var foot = Small(E(why)) + Small($"{Link(stop, one)} · {Link("Stop all Oggio emails", all)}", above: 4) + Small(E($"Oggio · {postal}"), above: 12);

        return Frame.Build(to, subject, Preheader(intro), site, rows.ToString(), foot, text.ToString(), dark: false, below: 24,
            top: Top(site, page, mailing.Hero == null ? null : site + mailing.Hero, mailing.HeroAlt));
    }

    private static string Preheader(string intro) => FirstSentence().Match(intro) is { Success: true } first ? first.Value : intro;

    /// <summary>How often updates go, inside a sentence.</summary>
    internal static string Often(string every) => every switch
    {
        CollectionEmails.Weekly => "every Thursday",
        CollectionEmails.Monthly => "once a month",
        _ => "when new events are added"
    };

    private static string Price(decimal? price) => price switch
    {
        0 => "Free",
        null => "Check price",
        _ => FormattableString.Invariant($"${price:0.##}")
    };
}
