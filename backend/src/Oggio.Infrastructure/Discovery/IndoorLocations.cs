using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class DropInCalendar
{
    // The row following a location can contain its service notice. Reject
    // an incomplete table or ambiguous row order instead of reporting that
    // there are no notices. The individual location links are never fetched.
    public LocationDirectory? Directory(IndoorDirectory policy, string content, DateTimeOffset at)
    {
        if (!policy.Approved || !content.Contains("</html>", StringComparison.OrdinalIgnoreCase)) return null;
        using var page = new HtmlParser().ParseDocument(content);
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike,[style]";
        if (CalendarIndex.Restricted(page) || page.QuerySelector("base[href]") != null ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != policy.Url.AbsoluteUri ||
            page.QuerySelectorAll("main table.locations-table > tbody") is not [var body] ||
            body.Closest(hidden) != null || body.Children.Length is 0 or > 512) return null;

        var sites = new Dictionary<string, IndoorLocation>(StringComparer.Ordinal);
        var pages = new HashSet<Uri>();
        var notices = 0;
        string? last = null;
        foreach (var row in body.Children)
        {
            if (row.LocalName != "tr" || row.Matches(hidden)) return null;
            if (row.ClassList.Contains("alert-wrapper"))
            {
                if (last == null || row.ClassList.Contains("location-row") ||
                    row.QuerySelectorAll(".location-alerts") is not [var alert] || Text(alert).Length == 0) return null;
                sites[last] = sites[last] with { Alert = true };
                last = null;
                notices++;
                continue;
            }
            if (!row.ClassList.Contains("location-row") ||
                row.GetAttribute("data-location-index") != sites.Count.ToString(CultureInfo.InvariantCulture) ||
                row.GetAttribute("data-location-types") is not { Length: > 0 and <= 256 } kinds ||
                row.QuerySelectorAll("td.locations-list-column-branch") is not [var cell] ||
                cell.Matches(hidden) || cell.QuerySelector(hidden) != null ||
                cell.QuerySelectorAll("a.location-name") is not [var link] ||
                cell.QuerySelectorAll(".location-address") is not [var address] ||
                !Uri.TryCreate(link.GetAttribute("href"), UriKind.Absolute, out var url) ||
                !Facts.PublicLink(url.AbsoluteUri) || url.Scheme != "https" || !url.IsDefaultPort ||
                url.IdnHost != policy.Url.IdnHost || url.Query.Length != 0 || url.Fragment.Length != 0 ||
                !url.AbsolutePath.StartsWith(policy.DetailPath, StringComparison.Ordinal) ||
                url.AbsolutePath[policy.DetailPath.Length..].Split('/') is not [{ Length: > 0 } slug, ""] ||
                !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || !pages.Add(url)) return null;
            last = Text(link);
            var street = Text(address);
            var tokens = kinds.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (last.Length is 0 or > 150 || street.Length is < 3 or > 120 || !street.Any(char.IsAsciiDigit) ||
                !sites.TryAdd(last, new(street, url, tokens.Contains("arenas") && !tokens.Contains("outdoor-rinks"),
                    tokens.Contains("indoor-pools") && !tokens.Contains("outdoor-pools"), false))) return null;
        }
        return sites.Count != 0 && page.QuerySelectorAll("main .location-alerts").Length == notices &&
            page.QuerySelectorAll("main .alert-wrapper").Length == notices
            ? new(policy, at, sites) : null;
    }

    // Only an explicitly reviewed programme and an independently confirmed
    // street can use a facility hint. An alert may concern a different room
    // or a future maintenance period. It is never proof of a cancellation.
    private static FacilityCheck? Facility(Source source, LocationDirectory? locations,
        ProgrammePolicy? programme, IElement row, string venue)
    {
        if (locations == null || locations.Policy != source.IndoorLocations || !locations.Policy.Approved ||
            programme == null || Category(row) != "cat-" + programme.Category ||
            source.Venues[venue].Street is not { } address || !locations.Sites.TryGetValue(venue, out var site) ||
            StreetKey(address) != StreetKey(site.Street)) return null;
        var indoor = programme switch
        {
            { Category: "swim", Activity: "Swim" } => site.Pool,
            { Category: "skate", Activity: "Skate" } => site.Arena,
            _ => false
        };
        return indoor ? new(site.Page.AbsoluteUri, true, site.Alert ? Notice.SiteNotice : Notice.NoneListed, locations.At) : null;
    }

    // Expand only a terminal street type and compass direction. Keep the
    // house number and every name token. Never infer a missing direction.
    private static string StreetKey(string address)
    {
        var words = address.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 3) return address.ToUpperInvariant();
        var last = words.Length - 1;
        var direction = words[last].TrimEnd('.') switch
        {
            "N" or "NORTH" => "NORTH", "S" or "SOUTH" => "SOUTH",
            "E" or "EAST" => "EAST", "W" or "WEST" => "WEST", _ => null
        };
        if (direction != null && last >= 3) words[last--] = direction;
        words[last] = words[last].TrimEnd('.') switch
        {
            "RD" => "ROAD", "DR" => "DRIVE", "BLVD" => "BOULEVARD", "ST" => "STREET", "AVE" => "AVENUE",
            _ => words[last]
        };
        return string.Join(' ', words);
    }
}
