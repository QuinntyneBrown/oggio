// Acceptance Test
// Traces to: L2-401
// Description: og renames a tag on every item, merges it into a tag in use, and deletes a tag everywhere, in the local
// database, with the Admin API's rules and a preview. The tag's colour moves with a rename and goes with a delete.
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgTagRenameTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static ItemTagRow Row(string kind, string item, string label, long ticks) => new()
    {
        Kind = kind, ItemId = item, Key = TagRules.Key(label), Label = label, AddedBy = "ada@example.org", AddedTicks = ticks
    };

    private Task Seed() => site.Seed(
        Row("event", "walk", "Date night", 1), Row("event", "walk", "Hidden gem", 2),
        Row("restaurant", "pasta", "Date night", 3), Row("restaurant", "pasta", "New and exciting", 4),
        Row("film", "1184918", "Hidden gem", 5), Row("event", "fair", "New and exciting", 6),
        new TagStyleRow { Key = "date night", Colour = "rose", Meaning = "Parents out.", UpdatedBy = "ada@example.org" },
        new TagStyleRow { Key = "hidden gem", Colour = "leaf", Meaning = "", UpdatedBy = "ada@example.org" },
        new TagStyleRow { Key = "new and exciting", Colour = "sun", Meaning = "", UpdatedBy = "ada@example.org" },
        new AdminDocument { Id = ItemTagStore.RevisionId, Data = "{}" });

    private async Task<string[]> Stored(string kind, string item)
    {
        await using var db = site.Db();
        return [.. (await db.ItemTags.AsNoTracking().Where(x => x.Kind == kind && x.ItemId == item).ToListAsync())
            .OrderBy(x => x.AddedTicks).Select(x => x.Label)];
    }

    private async Task<Dictionary<string, string>> Colours()
    {
        await using var db = site.Db();
        return await db.TagStyles.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Colour);
    }

    private async Task<Guid> Revision()
    {
        await using var db = site.Db();
        return (await db.AdminDocuments.AsNoTracking().SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version;
    }

    [Fact]
    public async Task L2_401_1_RenameMovesATagOnEveryItemWithItsColour()
    {
        await Seed();
        var before = await Revision();
        var renamed = site.Og("tags", "rename", "--local", "--from", "date NIGHT", "--to", "  Evening   out ");
        Assert.True(renamed.Exit == 0, renamed.Error);
        Assert.Contains("Renamed “Date night” to “Evening out” on 2 items.", renamed.Out);
        Assert.Equal(["Evening out", "Hidden gem"], await Stored("event", "walk"));
        Assert.Equal(["Evening out", "New and exciting"], await Stored("restaurant", "pasta"));
        var colours = await Colours();
        Assert.Equal("rose", colours["evening out"]);
        Assert.False(colours.ContainsKey("date night"));
        Assert.NotEqual(before, await Revision());

        // A change of letter case alone is a rename too.
        var cased = site.Og("tags", "rename", "--local", "--from", "Evening out", "--to", "Evening Out");
        Assert.True(cased.Exit == 0, cased.Error);
        Assert.Equal(["Evening Out", "New and exciting"], await Stored("restaurant", "pasta"));
        Assert.Equal("rose", (await Colours())["evening out"]);
    }

    [Fact]
    public async Task L2_401_1_RenameToATagInUseMergesThemAndKeepsTheTargetColour()
    {
        await Seed();
        var merged = site.Og("tags", "rename", "--local", "--from", "Hidden gem", "--to", "new and exciting");
        Assert.True(merged.Exit == 0, merged.Error);
        Assert.Contains("Merged “Hidden gem” into “New and exciting” on 2 items.", merged.Out);
        Assert.Equal(["Date night", "New and exciting"], await Stored("event", "walk"));
        Assert.Equal(["New and exciting"], await Stored("film", "1184918"));
        var colours = await Colours();
        Assert.Equal("sun", colours["new and exciting"]);
        Assert.False(colours.ContainsKey("hidden gem"));

        // An item that carried both keeps one.
        Assert.Equal(0, site.Og("tags", "rename", "--local", "--from", "Date night", "--to", "New and exciting").Exit);
        Assert.Equal(["New and exciting"], await Stored("restaurant", "pasta"));
    }

    [Fact]
    public async Task L2_401_2_DeleteTakesATagOffEveryItemAndForgetsItsColour()
    {
        await Seed();
        var deleted = site.Og("tags", "delete", "--local", "--tag", "HIDDEN GEM");
        Assert.True(deleted.Exit == 0, deleted.Error);
        Assert.Contains("Deleted “Hidden gem” from 2 items.", deleted.Out);
        Assert.Equal(["Date night"], await Stored("event", "walk"));
        Assert.Empty(await Stored("film", "1184918"));
        Assert.False((await Colours()).ContainsKey("hidden gem"));
    }

    [Theory]
    [InlineData("rename", "--from", "Sunny", "--to", "Rainy", "Nobody uses “Sunny” any more.")]
    [InlineData("delete", "--tag", "Sunny", null, null, "Nobody uses “Sunny” any more.")]
    [InlineData("rename", "--from", "Hidden gem", "--to", "one, two", "A tag can’t contain a comma or a line break.")]
    [InlineData("rename", "--from", "Hidden gem", "--to", " ", "Enter a tag.")]
    public async Task L2_401_3_AnUnknownTagOrAnInvalidNameChangesNothing(string verb, string flag, string value, string? other, string? second, string message)
    {
        await Seed();
        string[] args = other == null ? ["tags", verb, "--local", flag, value] : ["tags", verb, "--local", flag, value, other, second!];
        var refused = site.Og(args);
        Assert.Equal(2, refused.Exit);
        Assert.Contains(message, refused.Error);
        Assert.Equal(["Date night", "Hidden gem"], await Stored("event", "walk"));
    }

    [Fact]
    public async Task L2_401_4_ADryRunChangesNothingAndProductionNeedsConfirm()
    {
        await Seed();
        var preview = site.Og("tags", "rename", "--local", "--from", "Hidden gem", "--to", "Gem", "--dry-run");
        Assert.True(preview.Exit == 0, preview.Error);
        Assert.Contains("Would rename “Hidden gem” to “Gem” on 2 items.", preview.Out);
        var gone = site.Og("tags", "delete", "--local", "--tag", "Hidden gem", "--dry-run");
        Assert.Contains("Would delete “Hidden gem” from 2 items.", gone.Out);
        Assert.Equal(["Date night", "Hidden gem"], await Stored("event", "walk"));

        foreach (var args in new[] { new[] { "tags", "rename", "--production", "--from", "A", "--to", "B" }, ["tags", "delete", "--production", "--tag", "A"] })
        {
            var refused = site.Og(args);
            Assert.Equal(3, refused.Exit);
            Assert.Contains("--confirm", refused.Error);
        }
    }

    [Fact]
    public void L2_401_5_HelpListsRenameAndDeleteWithAnExampleOfEach()
    {
        var all = site.Og("--help");
        Assert.Equal(0, all.Exit);
        Assert.Contains("og tags rename", all.Out);
        Assert.Contains("og tags delete", all.Out);
        var one = site.Og("tags", "rename", "--help");
        Assert.Equal(0, one.Exit);
        Assert.Contains("--from", one.Out);
        Assert.Contains("--to", one.Out);
        Assert.Contains("og tags rename --production --from", one.Out);
        Assert.Contains("og tags delete --local --tag", site.Og("tags", "delete", "--help").Out);
    }
}
