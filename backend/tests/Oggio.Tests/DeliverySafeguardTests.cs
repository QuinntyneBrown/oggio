// Acceptance Test
// Traces to: L2-193, L2-194, L2-196
// Description: Choices and links cannot be hammered, mail leaves at a bounded rate, a late push expires, and an email holds no surname or age.
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Api.Push;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public class DeliverySafeguardTests
{
    private const string Preferences = "/api/account/preferences";
    private const string Subscription = "/api/account/push-subscription";

    private static void Refused(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.RetryAfter!.Delta > TimeSpan.Zero);
    }

    [Fact]
    public async Task AnAccountsChoicesAndSubscriptionsAreLimitedEachMinute()
    {
        await using var family = new Morning();
        await family.Start();
        family.Site.Clock.Advance(TimeSpan.FromMinutes(1));
        var device = new PushTests.Device();
        Task<HttpResponseMessage> Patch() => family.Browser.PatchAsJsonAsync(Preferences, new { emailTime = "08:00" });
        Task<HttpResponseMessage> Put() => family.Browser.PutAsJsonAsync(Subscription, device.Body);

        for (var i = 0; i < 30; i++) (await Patch()).EnsureSuccessStatusCode();
        Refused(await Patch());
        for (var i = 0; i < 10; i++) (await Put()).EnsureSuccessStatusCode();
        Refused(await Put());
        Refused(await family.Browser.SendAsync(new HttpRequestMessage(HttpMethod.Delete, Subscription)
        {
            Content = JsonContent.Create(new { endpoint = device.Endpoint }),
        }));

        family.Site.Clock.Advance(TimeSpan.FromMinutes(1));
        (await Patch()).EnsureSuccessStatusCode();
        (await Put()).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("GET", "/api/unsubscribe?t=")]
    [InlineData("POST", "/unsubscribe?t=")]
    public async Task OneAddressGetsTwentyUnsubscribeTriesAMinute(string method, string path)
    {
        await using var site = new AccountSite();
        using var visitor = site.Browser();
        Task<HttpResponseMessage> Try() => visitor.SendAsync(new HttpRequestMessage(new HttpMethod(method), path + "guess"));

        for (var i = 0; i < 20; i++) Assert.Equal(HttpStatusCode.NotFound, (await Try()).StatusCode);
        using var refused = await Try();

        Refused(refused);
        Assert.DoesNotContain("token", await refused.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NoMoreThanAHundredEmailsLeaveInAMinute()
    {
        var allowance = new MailAllowance(TimeProvider.System);
        for (var i = 0; i < 100; i++) Assert.True(allowance.TryTake());
        Assert.False(allowance.TryTake());

        await using var family = new Morning();
        await family.Start();
        await family.Listings("Family swim");
        family.Site.Clock.Set(At(18, 7, 0));
        var shared = family.Site.Services.GetRequiredService<MailAllowance>();
        while (shared.TryTake()) { }
        await family.RunAt(At(18, 7, 0));
        Assert.Empty(family.Outbox.Sent);
        await family.RunAt(At(18, 7, 1));
        Assert.Single(family.Outbox.Sent);
    }

    [Fact]
    public async Task AMorningEmailHoldsNoSurnameOrAgeAndItsOwnLinksCarryNoIdentity()
    {
        await using var family = new Morning();
        await family.Start();
        await family.Listings("Family swim");
        await family.RunAt(At(18, 7, 0));

        var mail = Assert.Single(family.Outbox.Sent);
        var words = mail.Subject + mail.Preheader + mail.Text;
        Assert.DoesNotContain("Rossi", words);
        Assert.DoesNotMatch(new Regex(@"\b7\b(?!:)|years? old|age 7", RegexOptions.IgnoreCase),
            // A link's signature is random text, so it can hold a lone 7.
            Regex.Replace(words, @"https?://\S+", ""));
        var own = Regex.Matches(mail.Text, @"https?://\S+").Select(m => new Uri(m.Value)).Where(u => u.Host == "oggio.ca").ToArray();
        Assert.Equal(["/today", "/unsubscribe"], own.Select(u => u.AbsolutePath));
        Assert.All(own, url =>
        {
            Assert.Equal("https", url.Scheme);
            Assert.DoesNotContain("maya", url.Query, StringComparison.OrdinalIgnoreCase);
            Assert.True(url.Query.Length == 0 || url.Query.StartsWith("?t="));
        });
    }

    [Theory]
    [InlineData(false, "14400")]
    [InlineData(true, "3600")]
    public void ALatePushExpires(bool changed, string seconds)
    {
        using var vapid = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        var keys = vapid.ExportParameters(true);
        var device = new PushTests.Device();
        var (p256dh, auth) = PushTests.Keys(device);
        var request = WebPush.Build(device.Endpoint, p256dh, auth, "{}"u8.ToArray(),
            new(System.Buffers.Text.Base64Url.EncodeToString((byte[])[4, .. keys.Q.X!, .. keys.Q.Y!]),
                System.Buffers.Text.Base64Url.EncodeToString(keys.D!), "mailto:operator@example.test"),
            DateTimeOffset.UnixEpoch, changed ? PushJob.ChangedFor : PushJob.ReadyFor);

        Assert.Equal(seconds, request.Headers.GetValues("TTL").Single());
        Assert.Equal("normal", request.Headers.GetValues("Urgency").Single());
    }
}
