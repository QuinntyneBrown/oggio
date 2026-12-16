// Acceptance Test
// Traces to: L2-162, L2-198, L2-201, L2-094
// Description: Resolve the city once at sign-in without keeping an address, coordinates or a raw browser signature.
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Oggio.Api.Accounts;
namespace Oggio.Tests;

public sealed class AccountCityTests
{
    private static readonly string DirectoryPath = Path.Combine(AppContext.BaseDirectory, "cities");

    [Theory]
    [InlineData("::ffff:192.0.2.17", "Ottawa")]
    [InlineData("2001:db8:1::7", "Montréal")]
    [InlineData("10.5.4.3", null)]
    [InlineData("::ffff:10.5.4.3", null)]
    [InlineData("fd81:abcd::123", null)]
    [InlineData("127.0.0.1", null)]
    [InlineData("::1", null)]
    [InlineData("198.51.100.6", null)]
    [InlineData("not-an-address", null)]
    public void LocalOrUnknownAddressesHaveNoCity(string address, string? city)
    {
        var settings = new ConfigurationManager { ["Accounts:CityDatabase"] = DirectoryPath };
        using var cities = new DeviceCity(settings);
        Assert.Equal(city, cities.From(address));
    }

    // The optional directory comes from an immutable release image. Reference
    // addresses are inputs to the local reader only. No DNS request is made.
    [Theory]
    [InlineData("192.0.2.17", "8.8.8.8")]
    [InlineData("2001:db8:1::7", "2001:4860:4860::8888")]
    public async Task TheDeviceListShowsTheOfflineCityForBothAddressFamilies(string fixture, string reference)
    {
        var maps = Environment.GetEnvironmentVariable("OGGIO_TEST_CITY_MAPS");
        var address = maps == null ? fixture : reference;
        await using var site = new AccountSite();
        await using var host = site.WithWebHostBuilder(builder =>
            builder.UseSetting("Accounts:CityDatabase", maps ?? DirectoryPath));
        using var browser = host.CreateClient(new() { BaseAddress = new(AccountSite.Origin), AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        await site.SignIn(browser, new GooglePerson("fictional-reader", "reader@example.test"), "sign-up");

        await using var db = site.Database();
        var city = (await db.AccountSessions.AsNoTracking().SingleAsync()).City;
        Assert.False(string.IsNullOrWhiteSpace(city), "No city was resolved from the supplied map.");
        var list = await browser.GetFromJsonAsync<JsonElement>("/api/account/sessions");
        var row = Assert.Single(list.GetProperty("sessions").EnumerateArray());
        Assert.Equal(city, row.GetProperty("place").GetString());
        Assert.DoesNotContain(address, row.GetRawText());
        Assert.DoesNotContain(address, Encoding.UTF8.GetString(await site.StoredBytes()));
    }

    [Fact]
    public void ALocalCheckoutWithoutTheDataStillAllowsSignIn()
    {
        using var cities = new DeviceCity(new ConfigurationManager());
        Assert.Null(cities.From("192.0.2.17"));
    }

    [Fact]
    public async Task OnlyTheCityAtSignInIsStoredEvenAfterTheDeviceMoves()
    {
        using var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log);
        await using var host = site.WithWebHostBuilder(builder => builder.UseSetting("Accounts:CityDatabase", DirectoryPath));
        using var browser = host.CreateClient(new() { BaseAddress = new(AccountSite.Origin), AllowAutoRedirect = false });
        var person = new GooglePerson("fictional-traveller", "juniper@example.org");
        browser.DefaultRequestHeaders.Add("X-Forwarded-For", "192.168.1.20, 192.0.2.17");
        await site.SignIn(browser, person, "sign-up");
        await using var db = site.Database();
        var original = await db.AccountSessions.AsNoTracking().SingleAsync();
        Assert.Equal("Ottawa", original.City);

        browser.DefaultRequestHeaders.Remove("X-Forwarded-For");
        browser.DefaultRequestHeaders.Add("X-Forwarded-For", "2001:db8:1::8");
        site.Clock.Advance(TimeSpan.FromHours(1));
        using var response = await browser.GetAsync("/api/account");
        response.EnsureSuccessStatusCode();
        Assert.Equal("Ottawa", (await db.AccountSessions.AsNoTracking().SingleAsync()).City);
        await site.SignIn(browser, person);
        Assert.Equal("Montréal", (await db.AccountSessions.AsNoTracking().SingleAsync(s => s.EndedAt == null)).City);
        var stored = Encoding.UTF8.GetString(await site.StoredBytes());
        foreach (var value in new[] { "192.0.2.17", "2001:db8:1::8", "192.168.1.20", "unused-postcode" })
        {
            Assert.DoesNotContain(value, stored);
            Assert.DoesNotContain(log.Records, entry => entry.Text.Contains(value));
            Assert.DoesNotContain(log.Spans, span => span.TagObjects.Any(tag => tag.Value?.ToString()?.Contains(value) == true));
        }
    }
}
