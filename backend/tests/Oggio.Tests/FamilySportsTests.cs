using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FamilySportsTests
{
    [Theory]
    [InlineData("Leisure Swim: Family", true)]
    [InlineData("Shinny with Family", true)]
    [InlineData("Table Tennis With Family", false)]
    [InlineData("Basketball: Family", false)]
    public void BoundedFamilyVariantsRetainAgesAndTheCityAdmissionPolicy(string title, bool free)
    {
        var session = Assert.Single(Read(title));
        Assert.Equal(free ? 0m : (decimal?)null, session.Price);
        Assert.False(session.FitsAges([]));
        Assert.False(session.FitsAges([7, 13]));
        Assert.True(session.FitsAges([7, 11]));
        Assert.Equal(title, session.Title);
        Assert.Equal(title.StartsWith("Leisure Swim"), session.Supervision != null);
    }

    [Theory]
    [InlineData("Adapted Leisure Swim: Family")]
    [InlineData("Basketball with Family (invitation only)")]
    [InlineData("Shinny with Family: advanced")]
    [InlineData("Unknown with Family")]
    public void DoesNotGuessAtRestrictedActivities(string title) => Assert.Empty(Read(title));

    [Theory]
    [InlineData("Leisure Swim: Open and Inclusive", true)]
    [InlineData("Leisure Skate (Pride Skate)", false)]
    public void OpenSessionsRequireThePublishedAllAgesBandAndKeepExistingPolicies(string title, bool swimming)
    {
        var session = Assert.Single(Read(title, "0", "None"));
        Assert.Equal(title, session.Title);
        Assert.Equal(0, session.Price);
        Assert.True(session.FitsAges([3, 15]));
        Assert.True(session.FitsAges([]));
        Assert.Equal(swimming, session.Supervision != null);
        Assert.Empty(Read(title, "13", "None"));
        Assert.Empty(Read(title, "0", "12"));
    }

    [Theory]
    [InlineData("Dance: Breakdance", "Dance")]
    [InlineData("Dance: Urban", "Dance")]
    [InlineData("Dance: Basics", "Dance")]
    [InlineData("Movie Time", "Movies")]
    public void YouthActivitiesKeepLocalAgeLimitsAndDoNotAssumeFreeAdmission(string title, string category)
    {
        var session = Assert.Single(Read(title, "14", "20"));
        Assert.Equal(title, session.Title);
        Assert.Equal(category, session.Category);
        Assert.Equal("Ages 14–20", session.Audience);
        Assert.True(session.FitsAges([14, 16]));
        Assert.False(session.FitsAges([13, 15]));
        Assert.False(session.FitsAges([]));
        Assert.Null(session.Price);
        Assert.Null(session.Supervision);
        Assert.Empty(Read(title, "14", "None"));
    }

    [Fact]
    public void CardioUsesTheSameAdmissionAndAgeRulesWithOrWithoutASubtitleSeparator()
    {
        var plain = Assert.Single(Read("Cardio Dance", "13", "None"));
        var colon = Assert.Single(Read("Cardio: Dance", "13", "None"));
        Assert.Equal(plain.Category, colon.Category);
        Assert.Equal(plain.Price, colon.Price);
        Assert.Equal(plain.Audience, colon.Audience);
        Assert.False(colon.FitsAges([12]));
    }

    [Theory]
    [InlineData("Parasport: Wheelchair Basketball", "0", "24")]
    [InlineData("Parasport: Wheelchair Basketball", "13", "30")]
    [InlineData("Parasport: Wheelchair Basketball", "13", "24")]
    [InlineData("Parasport: Wheelchair Basketball (team)", "13", "24")]
    [InlineData("Adapted Leisure Swim: Open and Inclusive", "0", "None")]
    [InlineData("Leisure Swim: Open and Inclusive (women)", "0", "None")]
    [InlineData("Leisure Skate (Pride Skate) (Unsupervised)", "0", "None")]
    [InlineData("Movie Time: Adults", "13", "24")]
    [InlineData("Dance: Invitation Only", "13", "24")]
    [InlineData("Dance: Breakdance (advanced)", "13", "24")]
    public void RestrictedOrUnreviewedVariantsCannotInheritTheOpenProgramme(string title, string min, string max) =>
        Assert.Empty(Read(title, min, max));

    [Fact]
    public void ReviewedCategoriesApplyToFutureSessionsAndRequireTheCompleteLabel()
    {
        var rule = new ProgrammePolicy("dance", "Youth", 13, 24, new("https://example.org/courses"), "Tap", "Dance");
        var policies = Load(rule);
        Assert.Single(Read("Dance: Tap", "13", "24", policies));
        Assert.Single(Read("Dance (Tap)", "15", "17", policies));
        Assert.Empty(Read("Dance: Tap", "12", "24", policies));
        Assert.Empty(Read("Dance: Tap", "13", "24", []));
        Assert.Empty(Read("Dance (Tap) Team", "13", "24", policies));
        Assert.Empty(Read("Dance: Tap", "13", "24", Load(rule with { Qualifier = "Other" })));
        Assert.Empty(Read("Leisure Skate: Youth", "0", "None",
            Load(new ProgrammePolicy("skate", "All ages", 0, 120, rule.Evidence, "Youth", "Leisure Skate"))));
    }

    [Fact]
    public void RulesCannotInventAdmissionOrConflictOverAnActivity()
    {
        var rule = new ProgrammePolicy("dance", "Youth", 13, 24, new("https://example.org/courses"), "Tap", "Dance");
        Assert.Throws<InvalidDataException>(() => Load(rule, rule with { Category = "movies" }));
        Assert.Throws<InvalidDataException>(() => Load(rule with { Activity = "Leisure Swim" }));
        Assert.Throws<InvalidDataException>(() => Load(rule with { Free = true }));
        Assert.Throws<InvalidDataException>(() => Load(rule with { MaxAge = 120 }));
        Assert.Throws<InvalidDataException>(() => Load(rule with { Qualifier = "Tap.*" }));
        Assert.Throws<InvalidDataException>(() => Load(rule with { Evidence = new("http://example.org/") }));
    }

    private static readonly Source City = Registry.Load().Sources.Single(s => s.Format == "toronto-drop-in");

    private static ProgrammePolicy[] Load(params ProgrammePolicy[] programmes)
    {
        var registry = new Registry([City with { Programmes = programmes }]);
        using var json = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(registry));
        return Registry.Read(json).Sources.Single().Programmes!;
    }

    private static Oggio.Domain.Listing[] Read(string title, string min = "6", string max = "12",
        ProgrammePolicy[]? programmes = null)
    {
        var city = new Source("Example", "toronto-drop-in", new Uri("https://example.org/"),
            "America/Toronto", true, "https://example.org/terms", new() { ["32"] = new(43.66, -79.44, "Centre") })
        {
            PoolSupervision = new(new("https://pool.example/entry"), [new(8, 3)]),
            Programmes = programmes ?? City.Programmes
        };
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);
        var row = new Dictionary<string, object>
        {
            ["Course Title"] = title, ["Age Min"] = min, ["Age Max"] = max, ["Location ID"] = "32",
            ["First Date"] = date, ["Last Date"] = date, ["DayOftheWeek"] = date.DayOfWeek.ToString(),
            ["Start Hour"] = 11, ["Start Minute"] = 15, ["End Hour"] = 13, ["End Min"] = 0
        };
        var data = JsonSerializer.Serialize(new { success = true, result = new { total = 1, records = new[] { row } } });
        return new TorontoAdapter().Parse(city, data).ToArray();
    }
}
