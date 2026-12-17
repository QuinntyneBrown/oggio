// Acceptance Test
// Traces to: L2-328
// Description: The server reads a collection's rule as the browser does. Both check the same table of rules, answers and messages.
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Tests;

public sealed class CollectionRuleTests
{
    private sealed record Chosen(string Rule, string[] Ids);
    private sealed record Problem(string Rule, string Message);
    private sealed record Table(string Today, CollectionCandidate[] Events, Chosen[] Rules, Problem[] Problems);

    private static readonly Table Shared = Read();
    private static Table Read()
    {
        using var stream = typeof(CollectionRuleTests).Assembly.GetManifestResourceStream("Oggio.Tests.Fixtures.collection-rules.json")!;
        return JsonSerializer.Deserialize<Table>(stream, JsonSerializerOptions.Web)!;
    }
    private static string[] Ids(string rule, IEnumerable<CollectionCandidate> events) =>
        [.. CollectionRule.Parse(rule).Choose(events, Shared.Today).Select(x => x.Id)];

    // L2-328 criteria 2 and 5.
    [Fact]
    public void ARuleChoosesTheSameEventsInTheSameOrderAsTheBrowser() =>
        Assert.All(Shared.Rules, x => Assert.Equal(x.Ids, Ids(x.Rule, Shared.Events)));

    // L2-328 criterion 3.
    [Fact]
    public void AProblemReadsAsItDoesInTheBrowser() =>
        Assert.All(Shared.Problems, x => Assert.Equal(x.Message, Assert.Throws<RuleProblemException>(() => CollectionRule.Parse(x.Rule)).Message));

    // L2-328 criterion 5: by date, then start time, then ID, whatever order they come in.
    [Fact]
    public void EventsThatTieGoByStartThenId()
    {
        var mixed = Shared.Events.Reverse().ToArray();
        Assert.Equal(["swim", "paddle", "story", "museum", "skate", "film"], Ids("price = null OR price >= 0", mixed));
        Assert.Equal(["swim", "film", "paddle", "story", "museum", "skate"], Ids("ORDER BY city DESC", mixed));
    }

    // A value no text can hold is refused, never an error.
    [Theory]
    [InlineData("title = \"\\ud800\"")]
    [InlineData("title = \"a\nb\"")]
    public void TextThatCannotBeReadIsAProblem(string rule) =>
        Assert.StartsWith("Check the double quotes.", Assert.Throws<RuleProblemException>(() => CollectionRule.Parse(rule)).Message);
}
