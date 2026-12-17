// Acceptance Test
// Traces to: L2-189, L2-190, L2-214, L2-289, L2-336
// Description: Every email is, to the character, the page that the browser checks open beside its mock. No mail app gets another look.
using Oggio.Api.Email;
using Oggio.Api.Share;
using Oggio.Domain;

namespace Oggio.Tests;

/// <summary>
/// The content is the mocks' own, so frontend/e2e/specs/emails.spec.ts can hold each email to its mock. After changing an
/// email on purpose, run these tests with UPDATE_EMAILS=1, then the browser checks.
/// </summary>
public sealed class EmailLookTests
{
    private const string Site = "https://oggio.ca", Maya = "maya.rossi@gmail.com", Stop = Site + "/unsubscribe?t=x";
    private const string Words = "Ada would love this. Want to meet us there?";
    private static readonly DateOnly Today = new(2026, 6, 13);
    private static readonly TimeSpan Summertime = TimeSpan.FromHours(-4);

    private static Pick Storytime(string confidence) => new("Animal tales storytime", "11:00 AM – 11:45 AM",
        "Rockcliffe Park branch, Ottawa Public Library", 6, "6 min drive", "Free", "https://www.biblioottawalibrary.ca/",
        "Ada loves animals, a 6-minute drive away. It starts after Ada's Ballet.", false, confidence);

    private static Pick Dinosaurs(string confidence) => new("Dinosaur dig and Lego build", "2:00 PM – 3:30 PM",
        "Main branch, Ottawa Public Library", 14, "14 min drive", "Free", "https://www.biblioottawalibrary.ca/",
        "Leo loves dinosaurs, a 14-minute drive away.", false, confidence);

    private static OutingDay Day(int ahead, string? title = null, string venue = "", string confidence = "Likely") => new(
        Today.AddDays(ahead), title == null ? [] : [Storytime(confidence) with { Title = title, Venue = venue }], 1, 30, "car");

    private static Mail Shared(SharedEvent item, string? note = null) => ShareEmail.Build("rosa@example.com", "Rosa", "Maya", note, item,
        Site, Stop, Stop, "Mailing address from the deployment’s settings");

    private static readonly SharedEvent Event = new("event", "3f9a1c2b4d5e6f70", "Animal tales storytime",
        "Sat 13 June · 11:00 AM – 11:45 AM", "Rockcliffe Park branch, Ottawa Public Library", "Cost", "Free", "/images/crafts.jpg",
        Site + "/e/animal-tales-storytime-rockcliffe-park-branch-3f9a1c2b4d5e6f70?from=signed");

    private static readonly CollectionMailing Summer = new("Summer by the Water", "Beaches, splash pads and paddling around Ottawa",
        "summer-by-the-water", "", "", "weekly", "/images/summer.jpg", "Children with buckets running along the water’s edge at sunset, a pier behind them", 18, 3,
        [
            new("Beach day at Petrie Island", "Petrie Island Beach", new(2026, 6, 14, 10, 0, 0, Summertime), 0, "beach", "/images/outdoors.jpg"),
            new("Sandcastle contest", "Britannia Beach", new(2026, 6, 20, 10, 30, 0, Summertime), 0, "castle", "/images/outdoors.jpg"),
            new("Family kayak tour", "Dow’s Lake Pavilion", new(2026, 6, 21, 9, 30, 0, Summertime), 25, "kayak", "/images/outdoors.jpg"),
        ]);

    private static Mail Update(CollectionMailing mailing) => CollectionUpdateEmail.Build("alex@example.com", mailing, Site, Stop, Stop,
        "Mailing address from the deployment’s settings");

    private static Mail Build(string name) => name switch
    {
        "morning-email/default" => MorningEmail.Build(Maya, "Maya", Today, [Storytime("Verified"), Dinosaurs("Verified")], Site, Stop),
        "morning-email/one" => MorningEmail.Build(Maya, "Maya", Today, [Storytime("Verified")], Site, Stop),
        "morning-email/likely" => MorningEmail.Build(Maya, "Maya", Today, [Storytime("Likely"), Dinosaurs("Likely")], Site, Stop),
        "sunday-email/default" => SundayEmail.Build(Maya,
        [
            Day(2), Day(3, "Lego builders", "St-Laurent branch"), Day(4, "Pyjama storytime", "Rockcliffe Park branch"), Day(5),
            Day(6, "Family movie night", "Main branch", "Early look"), Day(7, "Dinosaur dig and Lego build", "Main branch", "Early look"),
            Day(8, "Sunday songs and stories", "Vanier branch", "Early look"),
        ], Site, Stop),
        "export-email/default" => ExportEmail.Build(Maya, "Maya", Site, "token"),
        "share-email/default" => Shared(Event, Words),
        "share-email/plain" => Shared(Event with { Image = null }),
        "share-email/no-link" => Shared(Event with
        {
            Kind = "film", Title = "The Lighthouse Fox", When = "In theatres from Sat 13 June", Where = "Theatres near you",
            FactLabel = "Film", Fact = "PG · 1h 34m", Image = null, Link = null,
        }, Words),
        "collection-email/default" => Update(Summer with
        {
            Headline = "Three new ways to cool off",
            Intro = "Petrie Island opens for the season, and there’s a sandcastle contest at Britannia. Here’s what’s new by the water.",
        }),
        "collection-email/generated" => Update(Summer),
        "collection-email/confirm" => CollectionConfirmEmail.Build("alex@example.com", Summer.Name, Summer.Every, Summer.Hero!, Summer.HeroAlt, Site,
            Site + "/c/summer-by-the-water/confirm?t=gK7Yw2…", "Mailing address from the deployment’s settings"),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    [Theory]
    [InlineData("morning-email/default")]
    [InlineData("morning-email/one")]
    [InlineData("morning-email/likely")]
    [InlineData("sunday-email/default")]
    [InlineData("export-email/default")]
    [InlineData("share-email/default")]
    [InlineData("share-email/plain")]
    [InlineData("share-email/no-link")]
    [InlineData("collection-email/default")]
    [InlineData("collection-email/generated")]
    [InlineData("collection-email/confirm")]
    public void EachEmailIsThePageTheBrowserChecksOpen(string name)
    {
        var html = Build(name).Html;
        var file = Path.Combine(Repo(), "frontend/e2e/references/emails", name + ".html");
        if (Environment.GetEnvironmentVariable("UPDATE_EMAILS") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, html);
        }
        Assert.Equal(File.ReadAllText(file).ReplaceLineEndings("\n"), html);
    }

    private static string Repo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Dockerfile"))) dir = dir.Parent;
        return dir.FullName;
    }
}
