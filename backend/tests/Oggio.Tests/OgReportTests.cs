// Acceptance Test
// Traces to: L2-263
// Description: One summary on standard output, progress on standard error, safe diagnostics and stable exit codes.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
namespace Oggio.Tests;

public sealed class OgReportTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();
    private static DateTimeOffset Now => TransferSite.Now;
    private const string One = "https://one.example.org/calendar?key=SECRET-query";

    private async Task<string> Ready()
    {
        var listing = TransferSite.Listing("SECRET-title");
        await site.Seed(TransferSite.Approved(One), TransferSite.Row(One, new(One, Now.AddHours(-2), null, null, [listing])));
        return site.Write("in.json", EventFile.Document(OgPreviewTests.Feed(Now.AddHours(-1), One, listing with { Price = 5 })));
    }

    private static JsonElement Summary(string output)
    {
        var summary = JsonDocument.Parse(Assert.Single(output.Split('\n', StringSplitOptions.RemoveEmptyEntries))).RootElement;
        Assert.Equal(["operation", "target", "outcome", "counts", "elapsedMs"], summary.EnumerateObject().Select(p => p.Name));
        Assert.True(summary.GetProperty("elapsedMs").GetInt64() >= 0);
        return summary;
    }

    private static (string?, string?, string?) Head(JsonElement summary) =>
        (summary.GetProperty("operation").GetString(), summary.GetProperty("target").GetString(),
         summary.GetProperty("outcome").GetString());

    [Fact]
    public async Task L2_263_1_EveryOperationReportsOneSummaryWithProgressBySourceOnStandardError()
    {
        var input = await Ready();
        foreach (var (args, operation, target) in new (string[], string, string?)[]
        {
            (["export", "--local", "--output", site.File("out.json")], "export", "local"),
            (["validate", "--input", input], "validate", null),
            (["import", "--local", "--dry-run", "--input", input], "import", "local"),
            (["import", "--local", "--input", input], "import", "local")
        })
        {
            var result = site.Og(["events", .. args, "--json"]);
            Assert.Equal(0, result.Exit);
            Assert.Equal((operation, target, operation == "validate" ? "valid" : "completed"), Head(Summary(result.Out)));
            if (operation != "validate") Assert.Matches("source [0-9a-f]{16}: ", result.Error);
            Assert.DoesNotContain("SECRET", result.Out + result.Error);
        }
    }

    [Fact]
    public async Task L2_263_1_FailuresStillReportOneSummary()
    {
        var input = await Ready();
        var unconfirmed = site.Og("events", "import", "--production", "--input", input, "--json");
        Assert.Equal((3, ("import", "production", "refused")), (unconfirmed.Exit, Head(Summary(unconfirmed.Out))));

        File.WriteAllText(site.File("taken.json"), "mine");
        var taken = site.Og("events", "export", "--local", "--output", site.File("taken.json"), "--json");
        Assert.Equal((4, ("export", "local", "failed")), (taken.Exit, Head(Summary(taken.Out))));

        File.WriteAllText(site.File("bad.json"), "{\"SECRET\":");
        var invalid = site.Og("events", "import", "--local", "--input", site.File("bad.json"), "--json");
        Assert.Equal((2, ("import", "local", "invalid")), (invalid.Exit, Head(Summary(invalid.Out))));
        Assert.DoesNotContain("SECRET", invalid.Out + invalid.Error);
    }

    [Theory]
    [InlineData("export")]
    [InlineData("import")]
    public async Task L2_263_1_AnUnexpectedFailureExitsFourWithoutItsDetail(string operation)
    {
        var input = await Ready();
        site.Fault = _ => throw new InvalidOperationException("SECRET-detail");
        var result = operation == "export"
            ? site.Og("events", "export", "--local", "--output", site.File("out.json"), "--json")
            : site.Og("events", "import", "--local", "--input", input, "--json");
        Assert.Equal((4, (operation, "local", "failed")), (result.Exit, Head(Summary(result.Out))));
        Assert.DoesNotContain("SECRET", result.Out + result.Error);
        Assert.False(File.Exists(site.File("out.json")));
    }

    [Fact]
    public async Task L2_263_2_ExitCodesSeparateSuccessInputAccessFailureAndExclusion()
    {
        var input = await Ready();
        var walk = TransferSite.Listing("Walk");
        string Write(string name, params JsonObject[] feeds) => site.Write(name, EventFile.Document(feeds));
        var excluded = OgPreviewTests.Feed(Now, "https://unknown.example.org/c", walk);
        var both = Write("conflict.json", excluded,
            OgPreviewTests.Feed(Now, One, walk, walk with { Price = 9 }));
        int Import(string file, params string[] flags) =>
            site.Og(["events", "import", .. flags, "--input", file]).Exit;

        Assert.Equal(0, Import(input, "--local"));
        Assert.Equal(0, Import(input, "--local"));
        Assert.Equal(2, Import(input));
        Assert.Equal(2, Import(both, "--local"));
        Assert.Equal(3, Import(input, "--production"));
        Assert.Equal(4, Import(site.File("missing.json"), "--local"));
        Assert.Equal(5, Import(Write("excluded.json", (JsonObject)excluded.DeepClone()), "--local"));
    }
}
