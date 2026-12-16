#:project ../../../backend/tests/Oggio.Tests/Oggio.Tests.csproj
#:property PublishAot=false

using System.Buffers.Text;
using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Oggio.Tests;

// Only this loopback test host knows the fixture's code format. The browser still follows
// the real callback, which verifies the signed identity, nonce and one-use attempt.
Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_OGGIO_API",
    Path.GetFullPath("../backend/src/Oggio.Api"));
await using var site = new AccountSite(environment: "Development")
{
    WebRoot = Path.GetFullPath("dist/oggio/browser"),
};
// Only the separate Chrome registration check enables push. The profile and signing key are disposable.
if (Environment.GetEnvironmentVariable("OGGIO_BROWSER_PUSH") == "1")
{
    using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    var key = signer.ExportParameters(true);
    site.Settings["Push:PublicKey"] = Base64Url.EncodeToString((byte[])[4, .. key.Q.X!, .. key.Q.Y!]);
    site.Settings["Push:PrivateKey"] = Base64Url.EncodeToString(key.D!);
    site.Settings["Push:Subject"] = "mailto:operator@example.test";
}
site.Google.BrowserAnswer = code =>
{
    var parts = code.Split('.');
    if (parts.Length != 2 || parts[0].Length is < 1 or > 24 || !parts[0].All(char.IsAsciiLetterLower))
        throw new InvalidOperationException("Expected a fictional sign-in code.");
    var name = parts[0];
    return (new GooglePerson($"fixture-subject-{name}", $"{name}@example.org", $"Family {name}"), parts[1]);
};
site.UseKestrel(4786);
site.StartServer();
var lifetime = site.Services.GetRequiredService<IHostApplicationLifetime>();
await Task.Delay(Timeout.Infinite, lifetime.ApplicationStopping)
    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
