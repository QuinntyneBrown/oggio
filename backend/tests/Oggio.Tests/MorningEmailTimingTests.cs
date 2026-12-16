// Acceptance Test
// Traces to: L2-183, L2-184, L2-189
// Description: The morning email leaves at each of the five times in the household's own zone, follows a move, waits for a zone, labels what is not verified and stays inside five minutes for a month.
using System.Globalization;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Oggio.Api.Email;
using Oggio.Domain;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public class MorningEmailTimingTests
{
    [Theory]
    [InlineData("06:30", 6, 30)]
    [InlineData("07:00", 7, 0)]
    [InlineData("07:30", 7, 30)]
    [InlineData("08:00", 8, 0)]
    [InlineData("09:00", 9, 0)]
    public async Task EachOfTheFiveTimesSendsAtThatMinuteAndNotTheOneBefore(string time, int hour, int minute)
    {
        await using var morning = await new Morning().Start(time);
        await morning.Listings("Family swim");

        await morning.RunAt(At(18, hour, minute).AddMinutes(-1));
        Assert.Empty(morning.Outbox.Sent);
        await morning.RunAt(At(18, hour, minute));
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task AFamilyThatMovesHomeMovesItsEmailWithIt()
    {
        await using var morning = await new Morning().Start();
        (await morning.Browser.PutAsJsonAsync("/api/steps/location?returnToHousehold=true", new { place = "Vancouver" })).EnsureSuccessStatusCode();
        await morning.Listed("Family swim", At(18, 17, 0), At(18, 5, 0), 49.28, -123.12);
        var seven = SevenInVancouver(18);

        await morning.RunAt(At(18, 7, 0));
        await morning.RunAt(seven.AddMinutes(-1));
        Assert.Empty(morning.Outbox.Sent);
        await morning.RunAt(seven);
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task WithNoZoneYetTheSwitchTurnsOnAndSetupFinishedLaterDecidesTheTime()
    {
        await using var morning = new Morning();
        morning.Site.Clock.Set(At(17, 15, 0));
        var browser = morning.Site.Browser();
        await morning.Site.SignIn(browser, new("morning-ines", "ines.costa@example.test", "Ines Costa"), "sign-up");
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await browser.PatchAsJsonAsync("/api/account/preferences", new { emailPick = true })).EnsureSuccessStatusCode();
        await morning.Listings("Family swim");

        // Nothing can be picked for a family with no home, and the job carries on.
        await morning.RunAt(At(18, 7, 0));
        Assert.Empty(morning.Outbox.Sent);

        morning.Site.Clock.Set(At(18, 12, 0));
        foreach (var (key, answer) in new (string, object)[]
        {
            ("about", new { name = "Ines", home = "kids" }),
            ("children", new { children = new[] { new { name = "Rui", age = 7, interests = new[] { "Swimming" } } } }),
            ("faith", new { faith = (string?)null }),
            ("location", new { place = "Vancouver" }),
            ("driving", new { cars = 1, minutes = 30 }),
            ("commitments", new { }),
        })
            (await browser.PutAsJsonAsync("/api/steps/" + key, answer)).EnsureSuccessStatusCode();
        await morning.Listed("Family swim", At(19, 17, 0), At(19, 5, 0), 49.28, -123.12);

        await morning.RunAt(At(19, 7, 0));
        Assert.Empty(morning.Outbox.Sent);
        await morning.RunAt(SevenInVancouver(19));
        Assert.Equal("ines.costa@example.test", Assert.Single(morning.Outbox.Sent).To);
    }

    [Fact]
    public async Task OnePickGetsTheSingularHeadingAndNoLabelWhileTodayCallsItVerified()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");

        await morning.RunAt(At(18, 7, 0));
        var today = (await morning.Browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        var mail = Assert.Single(morning.Outbox.Sent);

        Assert.Equal("Verified", Assert.Single(today.Picks).Confidence);
        foreach (var part in new[] { mail.Text, System.Net.WebUtility.HtmlDecode(mail.Html) })
        {
            Assert.Contains("One good thing today, Maya.", part);
            Assert.DoesNotContain("Two good things", part);
            Assert.DoesNotMatch(@"Family swim \(", part);
        }
    }

    [Theory]
    [InlineData("Likely")]
    [InlineData("Early look")]
    public void APickShortOfVerifiedCarriesTodaysWordBesideItsTitleAndNeverVerified(string confidence)
    {
        var pick = new Pick("Family swim", "2:00 PM – 3:00 PM", "Regent Park Aquatic Centre", 9, "9 min drive", "Free",
            "https://www.toronto.ca/community-people/family-swim", "Leo loves swimming.", false, confidence);

        var mail = MorningEmail.Build("maya.rossi@example.test", "Maya", [pick], "https://oggio.ca", "https://oggio.ca/unsubscribe?t=x");

        foreach (var part in new[] { mail.Text, System.Net.WebUtility.HtmlDecode(mail.Html) })
        {
            Assert.Contains($"Family swim ({confidence})", part);
            Assert.DoesNotContain("Verified", part);
        }
        // The label stays out of the subject, which is the title alone.
        Assert.Equal("Today: Family swim", mail.Subject);
    }

    [Fact]
    public async Task TheEmailReadsAtSixteenPixelsWithLargeButtonsAndEnoughContrastInBothThemes()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        await morning.RunAt(At(18, 7, 0));
        var html = Assert.Single(morning.Outbox.Sent).Html;

        var parts = html.Split("@media (prefers-color-scheme:dark){");
        Assert.Equal(2, parts.Length);
        foreach (var theme in parts)
        {
            string Value(string rule, string property) =>
                Regex.Match(theme, Regex.Escape(rule) + @"\{[^}]*?(?<![-\w])" + property + @":(#[0-9a-f]{6})").Groups[1].Value;
            var page = Value("body", "background");
            Assert.True(Contrast(Value("body", "color"), page) >= 4.5);
            Assert.True(Contrast(Value("a", "color"), page) >= 4.5);
            Assert.True(Contrast(Value(".foot", "color"), page) >= 4.5);
            Assert.True(Contrast(Value(".button", "color"), Value(".button", "background")) >= 4.5);
        }
        Assert.Contains("min-height:44px", html);
        Assert.All(Regex.Matches(html, @"font-size:(\d+)px"), size => Assert.True(int.Parse(size.Groups[1].Value) >= 16));
        Assert.DoesNotMatch("<table|float:|position:", html);
    }

    /// <summary>
    /// L2-184 criterion 5, measured on the job itself: the sweep the server runs each minute, started at an
    /// awkward second, for a month that holds the spring change of clocks. It says nothing about a relay's own delay.
    /// </summary>
    [Fact]
    public async Task ForAMonthEveryEmailLeavesWithinFiveMinutesAfterItsTimeAndNeverBeforeIt()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        await using var morning = await new Morning().Start("07:30");
        var late = new List<TimeSpan>();
        for (var date = new DateOnly(2027, 3, 1); date.Month == 3; date = date.AddDays(1))
        {
            var due = MorningEmailJob.SendAt(date, new(7, 30), zone);
            await morning.Listed("Family swim", due.AddHours(7), due.AddHours(-2));
            for (var sweep = due.AddMinutes(-10).AddSeconds(41); sweep < due.AddMinutes(40); sweep = sweep.AddMinutes(1))
            {
                var before = morning.Outbox.Sent.Count;
                await morning.RunAt(sweep);
                if (morning.Outbox.Sent.Count > before) late.Add(sweep - due);
            }
        }

        Assert.Equal(31, late.Count);
        Assert.All(late, delay => Assert.InRange(delay, TimeSpan.Zero, TimeSpan.FromMinutes(5)));
        Assert.Equal(TimeSpan.FromSeconds(41), late.Max());
    }

    /// <summary>Asked of the zone itself, because British Columbia's offset from Toronto depends on the zone data installed.</summary>
    private static DateTimeOffset SevenInVancouver(int day)
    {
        var seven = MorningEmailJob.SendAt(new(2026, 12, day), new(7, 0), TimeZoneInfo.FindSystemTimeZoneById("America/Vancouver"));
        Assert.True(seven >= At(day, 9, 0));
        return seven;
    }

    private static double Contrast(string first, string second)
    {
        static double Light(string colour)
        {
            double Channel(int at)
            {
                var value = int.Parse(colour.AsSpan(at, 2), NumberStyles.HexNumber) / 255.0;
                return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
        }
        var (a, b) = (Light(first), Light(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }
}
