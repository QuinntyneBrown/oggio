namespace Oggio.Application.Discovery;

// One category index followed by at most one listing, across the whole
// calendar refresh. Cache failures too. Nothing is stored between runs.
internal sealed class CompanionPages(Source source, Func<Uri, string, Task<string>> read)
{
    public const int Limit = 2;
    private readonly Dictionary<Uri, string?> pages = [];

    public async Task<string> Read(Uri url)
    {
        if (source.Series?.Companion is not { Approved: true } other ||
            !url.IsAbsoluteUri || url.Fragment.Length != 0 || url.UserInfo.Length != 0)
            throw new InvalidDataException("Unapproved companion calendar.");
        if (pages.TryGetValue(url, out var content))
            return content ?? throw new InvalidDataException("Companion page unavailable.");
        if (pages.Count >= Limit || (pages.Count == 0
            ? url.AbsoluteUri != other.Url.AbsoluteUri
            : pages[other.Url] == null ||
                !LinkedCalendar.Approved(source with { Url = other.Url }, url, other.DetailPath)))
            throw new InvalidDataException("Outside the companion calendar scope.");

        pages[url] = null;
        return pages[url] = await read(url, other.Terms);
    }
}
