namespace Oggio.Application.Discovery;

// iMIS uses one page for every event. Both fields are required and come
// from the current public event list. No other parameters are forwarded.
public static class RegistrationLink
{
    public const string Page = "Event_display.aspx";

    public static bool Read(Uri url, out string key)
    {
        key = "";
        if (!url.IsAbsoluteUri || url is not { Scheme: "https", IsDefaultPort: true,
                UserInfo.Length: 0, Fragment.Length: 0 } ||
            url.Query.Length is < 2 or > 144 ||
            url.Query[1..].Split('&') is not [var first, var second] ||
            !first.StartsWith("EventKey=", StringComparison.Ordinal) ||
            !second.StartsWith("WebsiteKey=", StringComparison.Ordinal) ||
            !Guid.TryParseExact(second[11..], "D", out var site) || site == Guid.Empty ||
            !second[11..].Equals(site.ToString("D"), StringComparison.OrdinalIgnoreCase)) return false;
        var value = first[9..];
        if (value.Length is < 1 or > 64 || !value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            return false;
        key = value;
        return true;
    }
}
