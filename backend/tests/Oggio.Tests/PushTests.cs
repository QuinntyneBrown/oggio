// Acceptance Test
// Traces to: L2-185, L2-188, L2-191, L2-309
// Description: Push subscriptions belong to the signed-in account alone, and a push is encrypted for the one browser and holds nothing about the family.
using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Api.Push;

namespace Oggio.Tests;

public class PushTests
{
    private const string Path = "/api/account/push-subscription";
    private static readonly GooglePerson Maya = new("push-maya", "maya.rossi@example.test");
    private static readonly GooglePerson Omar = new("push-omar", "omar.haddad@example.test");

    /// <summary>A browser's side of Web Push: its key pair, secret and the decryption of RFC 8291.</summary>
    internal sealed class Device
    {
        private readonly ECDiffieHellman key = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        private readonly byte[] auth = RandomNumberGenerator.GetBytes(16);
        public string Endpoint { get; }
        public Device(string endpoint = "https://fcm.googleapis.com/fcm/send/fictional-device") => Endpoint = endpoint;
        private byte[] Public
        {
            get
            {
                var q = key.ExportParameters(false).Q;
                return [4, .. q.X!, .. q.Y!];
            }
        }
        public object Body => new { endpoint = Endpoint, keys = new { p256dh = Base64Url.EncodeToString(Public), auth = Base64Url.EncodeToString(auth) } };

        public string Decrypt(byte[] message)
        {
            var salt = message[..16];
            var sender = message[21..(21 + message[20])];
            using var other = ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256, Q = new() { X = sender[1..33], Y = sender[33..] },
            });
            var shared = key.DeriveRawSecretAgreement(other.PublicKey);
            byte[] info = [.. "WebPush: info\0"u8, .. Public, .. sender];
            var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, auth, info);
            var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
            var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());
            var sealedText = message[(21 + message[20])..];
            var plain = new byte[sealedText.Length - 16];
            using var aes = new AesGcm(cek, 16);
            aes.Decrypt(nonce, sealedText[..^16], sealedText[^16..], plain);
            Assert.Equal(2, plain[^1]);
            return Encoding.UTF8.GetString(plain[..^1]);
        }
    }

    private static Task<HttpResponseMessage> Delete(HttpClient browser, string endpoint) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Delete, Path) { Content = JsonContent.Create(new { endpoint }) });

    private static async Task<int> Stored(AccountSite site)
    {
        await using var db = site.Database();
        return db.PushSubscriptions.Count();
    }

    /// <summary>A deployment that delivers email, so choices can be changed.</summary>
    private static AccountSite Delivering(LoggingTests.Capture? log = null) => new(log: log)
    {
        Settings = new() { ["Email:Delivery"] = "true" },
        Configure = services => services.AddSingleton<IMailSender>(new MorningEmailTests.Outbox()),
    };

    /// <summary>A signed-in family with a household, which a subscription needs.</summary>
    private static async Task<HttpClient> Family(AccountSite site, GooglePerson person)
    {
        var browser = site.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await site.SignIn(browser, person, "sign-up");
        return browser;
    }

    [Theory]
    [InlineData("valid", true)]
    [InlineData("bad-public", false)]
    [InlineData("short-private", false)]
    [InlineData("unrelated-pair", false)]
    [InlineData("bad-subject", false)]
    public async Task OnlyAMatchingSigningPairAndOperatorAddressOfferPush(string setup, bool offered)
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var pair = signer.ExportParameters(true);
        var point = setup == "unrelated-pair" ? other.ExportParameters(false).Q : pair.Q;
        var open = setup == "bad-public" ? "invalid" : Base64Url.EncodeToString((byte[])[4, .. point.X!, .. point.Y!]);
        var secret = setup == "short-private" ? "YWJj" : Base64Url.EncodeToString(pair.D!);
        await using var site = new AccountSite
        {
            Settings = new()
            {
                ["Push:PublicKey"] = open,
                ["Push:PrivateKey"] = secret,
                ["Push:Subject"] = setup == "bad-subject" ? "mailto:" : "mailto:operator@example.test",
            },
        };
        using var browser = await Family(site, Maya);
        var delivery = await browser.GetStringAsync("/api/account/delivery");
        Assert.DoesNotContain(JsonSerializer.Serialize(secret), delivery);
        Assert.DoesNotContain("operator@", delivery);
        using var body = JsonDocument.Parse(delivery);
        Assert.Equal(offered ? open : null, body.RootElement.GetProperty("pushKey").GetString());
    }

    [Fact]
    public async Task ASubscriptionIsSavedOnceAndOnlyItsOwnerCanDeleteIt()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        using var omar = await Family(site, Omar);
        var device = new Device();

        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await maya.PutAsJsonAsync(Path, device.Body)).StatusCode);
        Assert.Equal(1, await Stored(site));
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(omar, device.Endpoint)).StatusCode);
        Assert.Equal(1, await Stored(site));
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await Delete(maya, device.Endpoint)).StatusCode);
        Assert.Equal(0, await Stored(site));
    }

    // L2-182 criterion 7.
    [Fact]
    public async Task DeletingTheHouseholdRemovesEverySubscription()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        (await maya.PutAsJsonAsync(Path, new Device().Body)).EnsureSuccessStatusCode();

        (await maya.DeleteAsync("/api/household")).EnsureSuccessStatusCode();

        Assert.Equal(0, await Stored(site));
    }

    [Fact]
    public async Task AnAccountKeepsTenSubscriptionsAndReadsAreNeverCached()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        for (var i = 0; i < 11; i++)
        {
            site.Clock.Advance(TimeSpan.FromSeconds(7));
            (await maya.PutAsJsonAsync(Path, new Device($"https://fcm.googleapis.com/fcm/send/device-{i}").Body)).EnsureSuccessStatusCode();
        }
        await using var db = site.Database();
        var kept = db.PushSubscriptions.Select(x => x.Endpoint).ToList();
        Assert.Equal(10, kept.Count);
        Assert.DoesNotContain("https://fcm.googleapis.com/fcm/send/device-0", kept);

        using var read = await maya.GetAsync("/api/account/preferences");
        Assert.True(read.Headers.CacheControl!.NoStore);
        Assert.Contains("Cookie", read.Headers.Vary);
    }

    [Theory]
    [InlineData("""{"endpoint":"http://fcm.googleapis.com/x","keys":{"p256dh":"P","auth":"A"}}""")]
    [InlineData("""{"endpoint":"https://fcm.googleapis.com/x"}""")]
    [InlineData("""{"endpoint":"https://fcm.googleapis.com/x","keys":{"p256dh":"short","auth":"short"}}""")]
    [InlineData("""{"endpoint":7,"keys":{}}""")]
    [InlineData("""{"endpoint":"https://fcm.googleapis.com/x","keys":{},"account":"other"}""")]
    public async Task ARefusedSubscriptionStoresNothing(string body)
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);

        var response = await maya.PutAsync(Path, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(0, await Stored(site));
    }

    [Theory]
    [InlineData("PUT", Path)]
    [InlineData("DELETE", Path)]
    [InlineData("PATCH", "/api/account/preferences")]
    public async Task WritesNeedASessionJsonAndTheAppsOwnOrigin(string method, string path)
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        using var visitor = site.Browser();
        var device = new Device();
        HttpRequestMessage Request(string type = "application/json") => new(new HttpMethod(method), path)
        {
            Content = new StringContent(JsonSerializer.Serialize(method == "PATCH" ? new { emailTime = "08:00" } : device.Body), Encoding.UTF8, type),
        };

        var signedOut = await visitor.SendAsync(Request());
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        Assert.False(signedOut.Headers.Contains("Set-Cookie"));
        var foreign = Request();
        foreign.Headers.Add("Origin", "https://elsewhere.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await maya.SendAsync(foreign)).StatusCode);
        var crossSite = Request();
        crossSite.Headers.Add("Sec-Fetch-Site", "cross-site");
        Assert.Equal(HttpStatusCode.Forbidden, (await maya.SendAsync(crossSite)).StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await maya.SendAsync(Request("text/plain"))).StatusCode);
    }

    [Fact]
    public async Task APushIsSealedForTheBrowserAndSignedByTheServer()
    {
        using var vapid = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keys = vapid.ExportParameters(true);
        var publicKey = Base64Url.EncodeToString((byte[])[4, .. keys.Q.X!, .. keys.Q.Y!]);
        var device = new Device();
        var request = WebPush.Build(device.Endpoint, Keys(device).P256dh, Keys(device).Auth,
            """{"title":"Today’s pick is ready"}"""u8.ToArray(),
            new(publicKey, Base64Url.EncodeToString(keys.D!), "mailto:operator@example.test"), DateTimeOffset.UnixEpoch.AddDays(20000), PushJob.ReadyFor);

        Assert.Equal("""{"title":"Today’s pick is ready"}""", device.Decrypt(await request.Content!.ReadAsByteArrayAsync()));
        Assert.Equal("aes128gcm", request.Content.Headers.ContentEncoding.Single());
        Assert.NotNull(request.Headers.GetValues("TTL").Single());
        var authorization = request.Headers.GetValues("Authorization").Single();
        var parts = authorization["vapid t=".Length..].Split(", k=");
        Assert.Equal(publicKey, parts[1]);
        var token = parts[0].Split('.');
        Assert.True(vapid.VerifyData(Encoding.ASCII.GetBytes(token[0] + "." + token[1]), Base64Url.DecodeFromChars(token[2]), HashAlgorithmName.SHA256));
        var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(token[1])).RootElement;
        Assert.Equal("https://fcm.googleapis.com", claims.GetProperty("aud").GetString());
        Assert.Equal("mailto:operator@example.test", claims.GetProperty("sub").GetString());
    }

    [Theory]
    [InlineData("PUT", Path)]
    [InlineData("DELETE", Path)]
    [InlineData("PATCH", "/api/account/preferences")]
    public async Task ABodyOverOneKilobyteIsRefused(string method, string path)
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        var body = "{\"endpoint\":\"https://fcm.googleapis.com/" + new string('a', 1100) + "\"}";

        using var response = await maya.SendAsync(new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task TheLogNamesNoAddressKeyOrChoice()
    {
        var log = new LoggingTests.Capture(_ => { });
        await using var site = Delivering(log);
        using var maya = await Family(site, Maya);
        var device = new Device("https://fcm.googleapis.com/fcm/send/secret-endpoint");

        (await maya.PutAsJsonAsync(Path, device.Body)).EnsureSuccessStatusCode();
        (await maya.PatchAsJsonAsync("/api/account/preferences", new { emailTime = "08:00" })).EnsureSuccessStatusCode();
        (await maya.GetAsync("/api/account/preferences")).EnsureSuccessStatusCode();
        (await Delete(maya, device.Endpoint)).EnsureSuccessStatusCode();

        var records = log.Records.Select(r => r.Text + " " + string.Join(" ", r.Fields.Values) + " " + r.Exception);
        var telemetry = log.Spans.SelectMany(span => span.TagObjects).Select(tag => $"{tag.Key}={tag.Value}");
        var captured = string.Join("\n", records.Concat(telemetry));
        var (p256dh, auth) = Keys(device);
        foreach (var secret in new[] { Maya.Email, "secret-endpoint", p256dh, auth, "America/Toronto", "08:00" })
            Assert.DoesNotContain(secret, captured, StringComparison.OrdinalIgnoreCase);
    }

    [Trait("Category", "Scale")]
    [Theory]
    [InlineData("GET")]
    [InlineData("PATCH")]
    public async Task TwoHundredWarmCallsMeetTheServerBudget(string method)
    {
        await using var site = Delivering();
        using var maya = await Family(site, Maya);
        async Task<double> Call(int i)
        {
            // Stay inside the real limits. The fixture clock does not affect the stopwatch.
            if (i % 30 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            using var response = method == "GET"
                ? await maya.GetAsync("/api/account/preferences")
                : await maya.PatchAsJsonAsync("/api/account/preferences", new { emailTime = i % 2 == 0 ? "08:00" : "09:00" });
            response.EnsureSuccessStatusCode();
            return System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        }
        for (var i = 0; i < 30; i++) await Call(i);
        var samples = new List<double>();
        for (var i = 0; i < 200; i++) samples.Add(await Call(i));
        samples.Sort();
        // The client's time includes the in-memory transport, so it bounds the server's.
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(samples[189] <= 50, $"{method} preferences p95 {samples[189]:F1} ms exceeds 50 ms.");
    }

    /// <summary>Stands in for the browsers' push services.</summary>
    private sealed class PushService : HttpMessageHandler
    {
        public List<(string Endpoint, byte[] Body)> Received { get; } = [];
        public HttpStatusCode Answer { get; set; } = HttpStatusCode.Created;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Received.Add((request.RequestUri!.ToString(), await request.Content!.ReadAsByteArrayAsync(token)));
            return new(Answer);
        }
    }

    private static async Task<(MorningEmailTests.Morning Family, PushService Service, PushJob Job)> Subscribed(params Device[] devices)
    {
        using var vapid = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keys = vapid.ExportParameters(true);
        var service = new PushService();
        var family = new MorningEmailTests.Morning(new()
        {
            ["Push:PublicKey"] = Base64Url.EncodeToString((byte[])[4, .. keys.Q.X!, .. keys.Q.Y!]),
            ["Push:PrivateKey"] = Base64Url.EncodeToString(keys.D!),
            ["Push:Subject"] = "mailto:operator@example.test",
        }, services => services.AddHttpClient(PushJob.Client).ConfigurePrimaryHttpMessageHandler(() => service));
        await family.Start();
        foreach (var device in devices)
            (await family.Browser.PutAsJsonAsync(Path, device.Body)).EnsureSuccessStatusCode();
        return (family, service, family.Site.Services.GetRequiredService<PushJob>());
    }

    private static async Task RunAt(MorningEmailTests.Morning family, PushJob job, int hour)
    {
        family.Site.Clock.Set(MorningEmailTests.At(18, hour, 0));
        await job.Run(default);
    }

    [Fact]
    public async Task ExcludedOutingsReachNeitherMorningMailNorPush()
    {
        var (family, service, job) = await Subscribed(new Device());
        await using var _ = family;
        await family.Listings("Family swim");
        (await family.Browser.PutAsJsonAsync("/api/personalisation", new { level = new { swimming = "never" } }))
            .EnsureSuccessStatusCode();
        await family.RunAt(MorningEmailTests.At(18, 7, 0));
        await RunAt(family, job, 8);
        Assert.Empty(family.Outbox.Sent);
        Assert.Empty(service.Received);
        (await family.Browser.DeleteAsync("/api/personalisation")).EnsureSuccessStatusCode();
        await RunAt(family, job, 9);
        Assert.Single(service.Received);
    }

    [Fact]
    public async Task OnePushWhenThePickIsReadyAndOneMoreWhenItChanges()
    {
        var phone = new Device();
        var (family, service, job) = await Subscribed(phone);
        await using var _ = family;

        await RunAt(family, job, 8);
        Assert.Empty(service.Received);
        await family.Listings("Family swim");
        await RunAt(family, job, 8);
        await RunAt(family, job, 9);
        var first = JsonDocument.Parse(phone.Decrypt(Assert.Single(service.Received).Body)).RootElement;
        Assert.Equal(["title", "body", "url"], first.EnumerateObject().Select(x => x.Name));
        Assert.Equal("Today’s pick is ready", first.GetProperty("title").GetString());
        Assert.Equal("Family swim · 2:00 PM", first.GetProperty("body").GetString());
        Assert.Equal("/", first.GetProperty("url").GetString());

        await family.Listings("Early story time");
        await RunAt(family, job, 10);
        Assert.Equal(2, service.Received.Count);
        Assert.Equal("Today’s pick changed", JsonDocument.Parse(phone.Decrypt(service.Received[1].Body)).RootElement.GetProperty("title").GetString());

        await family.Listings("Another change");
        await RunAt(family, job, 11);
        Assert.Equal(2, service.Received.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, 1, 0)]
    [InlineData(HttpStatusCode.Gone, 1, 0)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 3, 1)]
    public async Task AGoneSubscriptionIsDeletedAndOtherFailuresAreTriedTwiceMore(HttpStatusCode answer, int calls, int kept)
    {
        var (family, service, job) = await Subscribed(new Device());
        await using var _ = family;
        service.Answer = answer;
        await family.Listings("Family swim");

        await RunAt(family, job, 8);
        await RunAt(family, job, 9);

        Assert.Equal(calls, service.Received.Count);
        Assert.Equal(kept, await Stored(family.Site));
    }

    [Fact]
    public async Task OnlyThePushServicesOfBrowsersAreEverCalledAndSigningOutStopsPushes()
    {
        var (family, service, job) = await Subscribed(new Device("https://internal.example.test/hook"), new Device("https://web.push.apple.com/fictional"));
        await using var _ = family;
        await family.Listings("Family swim");
        await RunAt(family, job, 8);
        Assert.Equal("https://web.push.apple.com/fictional", Assert.Single(service.Received).Endpoint);

        (await family.Browser.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        await family.Listings("Early story time", "Family swim");
        await RunAt(family, job, 10);
        Assert.Single(service.Received);
    }

    internal static (string P256dh, string Auth) Keys(Device device)
    {
        var body = JsonSerializer.SerializeToElement(device.Body).GetProperty("keys");
        return (body.GetProperty("p256dh").GetString()!, body.GetProperty("auth").GetString()!);
    }
}
