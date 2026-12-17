using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Oggio.Api;

/// <summary>What a link to one page says about it. The words are plain text.</summary>
public sealed record PageTags(string Title, string Description, string Address, string Image, string ImageAlt)
{
    /// <summary>Search engines leave the page out.</summary>
    public bool Hidden { get; init; }
}

/// <summary>
/// The family app's document with one page's own title, description, picture and canonical address in place of the
/// site's, so that link previews and search engines read them before any script runs (L2-299, L2-334).
/// </summary>
public sealed partial class AppShell(IWebHostEnvironment host, IConfiguration config)
{
    private const string NoIndex = """<meta name="robots" content="noindex" />""";

    // The tags a page replaces. Everything else in the document stays as the build wrote it.
    [GeneratedRegex("""<title>.*?</title>\s*|<meta\s+name="(?:description|robots|twitter:(?:title|description|image|image:alt))"[^>]*>\s*|<meta\s+property="og:(?:url|title|description|type|image[^"]*)"[^>]*>\s*|<link\s+rel="canonical"[^>]*>\s*""",
        RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Replaced();

    private (DateTimeOffset Modified, string Html)? saved;

    public string Site => (config["Email:SiteUrl"] ?? "https://oggio.ca").TrimEnd('/');

    /// <summary>The document for an address that leads to nothing.</summary>
    public (string Html, string Tag) Missing() => Tagged(Insert(Read(), NoIndex));

    public (string Html, string Tag) Write(PageTags page)
    {
        var tags = new StringBuilder();
        void Add(string format, string value) => tags.Append(string.Format(CultureInfo.InvariantCulture, format, WebUtility.HtmlEncode(value))).Append('\n');
        Add("<title>{0}</title>", page.Title);
        Add("""<meta name="description" content="{0}" />""", page.Description);
        Add("""<link rel="canonical" href="{0}" />""", page.Address);
        if (page.Hidden) tags.Append(NoIndex).Append('\n');
        tags.Append("""<meta property="og:type" content="website" />""").Append('\n');
        Add("""<meta property="og:url" content="{0}" />""", page.Address);
        Add("""<meta property="og:title" content="{0}" />""", page.Title);
        Add("""<meta property="og:description" content="{0}" />""", page.Description);
        Add("""<meta property="og:image" content="{0}" />""", page.Image);
        Add("""<meta property="og:image:alt" content="{0}" />""", page.ImageAlt);
        Add("""<meta name="twitter:title" content="{0}" />""", page.Title);
        Add("""<meta name="twitter:description" content="{0}" />""", page.Description);
        Add("""<meta name="twitter:image" content="{0}" />""", page.Image);
        Add("""<meta name="twitter:image:alt" content="{0}" />""", page.ImageAlt);
        return Tagged(Insert(Replaced().Replace(Read(), ""), tags.ToString().TrimEnd('\n')));
    }

    private static (string Html, string Tag) Tagged(string html) =>
        (html, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(html)))[..32]);

    private static string Insert(string html, string tags)
    {
        var at = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        return at < 0 ? tags + "\n" + html : html[..at] + tags + "\n" + html[at..];
    }

    private string Read()
    {
        var file = host.WebRootFileProvider.GetFileInfo("index.html");
        if (!file.Exists) return "";
        if (saved is { } read && read.Modified == file.LastModified) return read.Html;
        using var reader = new StreamReader(file.CreateReadStream(), Encoding.UTF8);
        var html = reader.ReadToEnd();
        saved = (file.LastModified, html);
        return html;
    }
}
