// Acceptance Test
// Traces to: L2-253
// Description: Print the og version and help offline, and reject command lines og does not understand.
using Oggio.Cli;
namespace Oggio.Tests;

public sealed class OgCommandTests
{
    private static (int Exit, string Out, string Error) Og(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        // Help, version and usage errors must not look for any configuration or database.
        var environment = new CliEnvironment(_ => throw new InvalidOperationException("Read configuration."));
        var exit = CliHost.Run(args, output, error, environment);
        return (exit, output.ToString(), error.ToString());
    }

    [Fact]
    public void L2_253_1_VersionPrintsThePackageVersion()
    {
        var result = Og("--version");
        Assert.Equal(0, result.Exit);
        Assert.Matches(@"^\d+\.\d+\.\d+\s*$", result.Out);
        Assert.Equal(CliHost.Version + Environment.NewLine, result.Out);
        Assert.Empty(result.Error);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("events", "--help")]
    [InlineData("events", "import", "--help")]
    public void L2_253_2_HelpNeedsNoDatabaseConfiguration(params string[] args)
    {
        var result = Og(args);
        Assert.Equal(0, result.Exit);
        Assert.Empty(result.Error);
    }

    [Fact]
    public void L2_253_2_HelpListsCommandsExamplesFlagsAndExitCodes()
    {
        var help = Og("--help").Out;
        foreach (var expected in new[]
        {
            "og events export --local --output events.json",
            "og events validate --input events.json",
            "og events import --production --input events.json --dry-run",
            "og events import --production --input events.json --confirm",
            "--local", "--production", "--output", "--input", "--dry-run", "--confirm", "--json", "--version"
        })
            Assert.Contains(expected, help);
        foreach (var code in new[] { "0 ", "2 ", "3 ", "4 ", "5 " })
            Assert.Contains("  " + code, help);
    }

    [Theory]
    [InlineData()]
    [InlineData("publish")]
    [InlineData("events")]
    [InlineData("events", "delete")]
    [InlineData("events", "validate", "--local")]
    [InlineData("events", "validate", "--input")]
    [InlineData("events", "export", "--local", "--output", "a.json", "--output", "b.json")]
    [InlineData("events", "export", "--password", "secret")]
    public void L2_253_2_UnknownCommandLinesExitTwoWithoutEchoingValues(params string[] args)
    {
        var result = Og(args);
        Assert.Equal(2, result.Exit);
        Assert.Empty(result.Out);
        Assert.Contains("og --help", result.Error);
        Assert.DoesNotContain("secret", result.Error);
    }
}
