// Acceptance Test
// Traces to: L2-063
// Description: Verify every enabled registry source is named in docs/sources.md with its licence or terms and a coverage and exclusions row.
using Oggio.Application.Discovery;
namespace Oggio.Tests;

public class SourceDocumentationTests
{
    private static string Host(Uri url) => url.IdnHost.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? url.IdnHost[4..] : url.IdnHost;

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dockerfile"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    public void EveryEnabledSourceIsDocumentedWithItsTermsCoverageAndExclusions()
    {
        var doc = File.ReadAllText(Path.Combine(Root(), "docs/sources.md")).Replace("\r\n", "\n");
        // A source is described either in a table row or in a paragraph of prose.
        var paragraphs = doc.Split("\n\n").Concat(doc.Split('\n').Where(l => l.StartsWith('|'))).ToArray();
        var enabled = Registry.Load(includeLocal: true).Sources.Where(s => s.Approved).ToArray();
        Assert.NotEmpty(enabled);
        var problems = new List<string>();
        foreach (var source in enabled)
        {
            var host = Host(source.Url);
            var terms = Uri.TryCreate(source.Terms, UriKind.Absolute, out var t) ? Host(t) : null;
            if (terms == null) problems.Add($"{host} has no licence or terms URL");
            var described = paragraphs.Where(p => p.Contains(host, StringComparison.OrdinalIgnoreCase) ||
                terms != null && p.Contains(terms, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (described.Length == 0) problems.Add($"{host} is not named in docs/sources.md");
            else if (described.All(p => p.Length < 120)) problems.Add($"{host} has no coverage and exclusions text");
            else if (terms != null && !doc.Contains(terms, StringComparison.OrdinalIgnoreCase))
                problems.Add($"{host} does not name its licence or terms ({terms})");
        }
        Assert.Empty(problems);
    }
}
